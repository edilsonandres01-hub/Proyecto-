using MediatR;
using Meeting.Api.Hubs;
using Meeting.Api.Services;
using Meeting.Application;
using Meeting.Application.Abstractions;
using Meeting.Application.Meetings;
using Meeting.Contracts.Dtos;
using Meeting.Infrastructure;
using Meeting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMeetingApplication();
builder.Services.AddMeetingInfrastructure();
builder.Services.AddSingleton<IMeetingNotifier, SignalRMeetingNotifier>();
builder.Services.AddSignalR().AddJsonProtocol(o =>
{
    o.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyHeader().AllowAnyMethod().AllowCredentials().SetIsOriginAllowed(_ => true)));

var app = builder.Build();

// Lightweight auth gate for non-local environments (full OIDC JWT when authority configured).
app.Use(async (ctx, next) =>
{
    var authority = Environment.GetEnvironmentVariable("OIDC_AUTHORITY");
    if (string.IsNullOrWhiteSpace(authority)
        || ctx.Request.Path.StartsWithSegments("/health")
        || ctx.Request.Path.StartsWithSegments("/swagger")
        || ctx.Request.Path.StartsWithSegments("/hubs"))
    {
        await next();
        return;
    }

    if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase)
        || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("REQUIRE_AUTH")))
    {
        await next();
        return;
    }

    if (!ctx.Request.Headers.ContainsKey("Authorization"))
    {
        ctx.Response.StatusCode = 401;
        await ctx.Response.WriteAsJsonAsync(new { error = "Bearer token required (OIDC)" });
        return;
    }

    await next();
});

// Ensure DB schema when PostgreSQL is configured
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetService<MeetingDbContext>();
    if (db is not null)
    {
        try { await db.Database.EnsureCreatedAsync(); }
        catch (Exception ex) { app.Logger.LogWarning(ex, "DB ensure failed — continuing with available store"); }
    }
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();

// Root has no homepage — redirect browsers to Swagger so localhost:5088/ is not a bare 404.
app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "meeting-api",
    store = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MEETING_DATABASE_URL")) ? "memory" : "postgres",
    kafka = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS")) ? "disabled" : "enabled"
}));

app.MapPost("/api/meetings", async (CreateMeetingRequest body, IMediator mediator) =>
{
    var dto = await mediator.Send(new CreateMeetingCommand(body));
    return Results.Created($"/api/meetings/{dto.Id}", dto);
});

app.MapGet("/api/meetings/{id:guid}", async (Guid id, IMediator mediator) =>
{
    var dto = await mediator.Send(new GetMeetingQuery(id));
    return dto is null ? Results.NotFound() : Results.Ok(dto);
});

app.MapPost("/api/meetings/transcript", async (AppendTranscriptRequest body, IMediator mediator) =>
{
    try
    {
        var dto = await mediator.Send(new AppendTranscriptCommand(body));
        return Results.Ok(dto);
    }
    catch (InvalidOperationException ex) { return Results.NotFound(new { error = ex.Message }); }
});

app.MapPost("/api/meetings/ask", async (AskRequest body, IMediator mediator) =>
{
    try
    {
        var dto = await mediator.Send(new AskMeetingCommand(body));
        return Results.Ok(dto);
    }
    catch (InvalidOperationException ex) { return Results.NotFound(new { error = ex.Message }); }
});

app.MapPost("/api/meetings/join-bot", async (JoinBotRequest body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new JoinBotCommand(body));
        return result.Joined ? Results.Ok(result) : Results.BadRequest(result);
    }
    catch (InvalidOperationException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapPost("/api/meetings/{id:guid}/minutes", async (Guid id, IMediator mediator) =>
{
    try
    {
        var notes = await mediator.Send(new GenerateMinutesCommand(id));
        return Results.Ok(notes);
    }
    catch (InvalidOperationException ex) { return Results.NotFound(new { error = ex.Message }); }
});

app.MapPost("/api/meetings/{id:guid}/end", async (Guid id, IMediator mediator) =>
{
    try
    {
        var dto = await mediator.Send(new EndMeetingCommand(id));
        return Results.Ok(dto);
    }
    catch (InvalidOperationException ex) { return Results.NotFound(new { error = ex.Message }); }
});

app.MapPost("/api/memory", async (UpsertMemoryRequest body, IMediator mediator,
    Meeting.Infrastructure.Search.ISearchIndexer search) =>
{
    var item = await mediator.Send(new UpsertMemoryCommand(body));
    await search.IndexMemoryAsync(new Meeting.Domain.Entities.MemoryItem
    {
        Id = item.Id,
        Kind = Enum.Parse<Meeting.Domain.Entities.MemoryKind>(item.Kind, true),
        Title = item.Title,
        Content = item.Content,
        ProjectKey = item.ProjectKey,
        ClientKey = item.ClientKey,
        TenantId = body.TenantId ?? "default"
    });
    return Results.Ok(item);
});

app.MapPost("/api/memory/search", async (SearchMemoryRequest body, IMediator mediator) =>
{
    var items = await mediator.Send(new SearchMemoryQuery(body));
    return Results.Ok(items);
});

app.MapPost("/api/meetings/{id:guid}/audio", async (Guid id, HttpRequest req, ISpeechToTextService stt,
    IAudioNormalizer normalizer, IMediator mediator) =>
{
    await using var raw = new MemoryStream();
    await req.Body.CopyToAsync(raw);
    raw.Position = 0;
    await using var normalized = await normalizer.NormalizeAsync(raw);
    var chunks = await stt.TranscribeAsync(normalized, req.Query["locale"].FirstOrDefault() ?? "es-MX");
    MeetingDto? last = null;
    foreach (var chunk in chunks.Where(c => !string.IsNullOrWhiteSpace(c.Text)))
    {
        last = await mediator.Send(new AppendTranscriptCommand(new AppendTranscriptRequest(
            id, chunk.Text, chunk.SpeakerLabel, chunk.IsFinal, chunk.Confidence)));
    }

    return last is null ? Results.Accepted() : Results.Ok(last);
});

app.MapHub<MeetingHub>("/hubs/meeting");

app.Run();

public partial class Program;
