using MediatR;
using Meeting.Api.Hubs;
using Meeting.Api.Services;
using Meeting.Application;
using Meeting.Application.Abstractions;
using Meeting.Application.Meetings;
using Meeting.Contracts.Dtos;
using Meeting.Infrastructure;
using Meeting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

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

var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? "http://localhost:3000")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
var isDevelopment = builder.Environment.IsDevelopment();

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    if (isDevelopment && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CORS_ORIGINS")))
    {
        p.AllowAnyHeader().AllowAnyMethod().AllowCredentials().SetIsOriginAllowed(_ => true);
    }
    else
    {
        p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    }
}));

var oidcAuthority = Environment.GetEnvironmentVariable("OIDC_AUTHORITY");
var requireAuth = string.Equals(Environment.GetEnvironmentVariable("REQUIRE_AUTH"), "true", StringComparison.OrdinalIgnoreCase);
var oidcAudience = Environment.GetEnvironmentVariable("OIDC_AUDIENCE");

if (requireAuth && !string.IsNullOrWhiteSpace(oidcAuthority))
{
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = oidcAuthority;
            options.Audience = oidcAudience;
            options.RequireHttpsMetadata = !isDevelopment;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = !string.IsNullOrWhiteSpace(oidcAudience),
                ValidateIssuer = true,
                ValidateLifetime = true,
                NameClaimType = "sub",
            };
            // SignalR: token via query string
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = ctx =>
                {
                    var accessToken = ctx.Request.Query["access_token"];
                    var path = ctx.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    {
                        ctx.Token = accessToken;
                    }
                    return Task.CompletedTask;
                }
            };
        });
    builder.Services.AddAuthorization();
}
else if (requireAuth && string.IsNullOrWhiteSpace(oidcAuthority))
{
    throw new InvalidOperationException("REQUIRE_AUTH=true requires OIDC_AUTHORITY for JWT validation.");
}

var app = builder.Build();

// Apply EF migrations when Postgres is configured
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetService<MeetingDbContext>();
    if (db is not null)
    {
        try
        {
            await db.Database.MigrateAsync();
            app.Logger.LogInformation("Meeting database migrations applied");
        }
        catch (Exception ex)
        {
            if (app.Environment.IsProduction())
                throw;
            app.Logger.LogWarning(ex, "DB migrate failed — continuing with available store (non-Production)");
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

if (requireAuth && !string.IsNullOrWhiteSpace(oidcAuthority))
{
    app.UseAuthentication();
    app.UseAuthorization();
}

if (app.Environment.IsDevelopment())
{
    app.MapGet("/", () => Results.Redirect("/swagger"));
}
else
{
    app.MapGet("/", () => Results.Ok(new
    {
        service = "meeting-api",
        health = "/health",
        docs = "Swagger disabled outside Development"
    }));
}

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "meeting-api",
    store = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MEETING_DATABASE_URL"))
             && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DATABASE_URL"))
        ? "memory"
        : "postgres",
    kafka = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS")) ? "disabled" : "enabled",
    auth = requireAuth ? "jwt" : "open",
    demoMode = DemoMode.IsAllowed()
}));

var meetings = app.MapGroup("/api/meetings");
var memory = app.MapGroup("/api/memory");
if (requireAuth && !string.IsNullOrWhiteSpace(oidcAuthority))
{
    meetings.RequireAuthorization();
    memory.RequireAuthorization();
}

meetings.MapPost("", async (CreateMeetingRequest body, IMediator mediator) =>
{
    try
    {
        var dto = await mediator.Send(new CreateMeetingCommand(body));
        return Results.Created($"/api/meetings/{dto.Id}", dto);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

meetings.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
{
    var dto = await mediator.Send(new GetMeetingQuery(id));
    return dto is null ? Results.NotFound() : Results.Ok(dto);
});

meetings.MapPost("/transcript", async (AppendTranscriptRequest body, IMediator mediator) =>
{
    try
    {
        var dto = await mediator.Send(new AppendTranscriptCommand(body));
        return Results.Ok(dto);
    }
    catch (InvalidOperationException ex) { return Results.NotFound(new { error = ex.Message }); }
});

meetings.MapPost("/ask", async (AskRequest body, IMediator mediator) =>
{
    try
    {
        var dto = await mediator.Send(new AskMeetingCommand(body));
        return Results.Ok(dto);
    }
    catch (InvalidOperationException ex) { return Results.NotFound(new { error = ex.Message }); }
});

meetings.MapPost("/join-bot", async (JoinBotRequest body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new JoinBotCommand(body));
        return result.Joined ? Results.Ok(result) : Results.BadRequest(new { error = result.Message, sessionId = result.ExternalSessionId, joined = false });
    }
    catch (InvalidOperationException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

meetings.MapPost("/{id:guid}/minutes", async (Guid id, IMediator mediator) =>
{
    try
    {
        var notes = await mediator.Send(new GenerateMinutesCommand(id));
        return Results.Ok(notes);
    }
    catch (InvalidOperationException ex) { return Results.NotFound(new { error = ex.Message }); }
});

meetings.MapPost("/{id:guid}/end", async (Guid id, IMediator mediator) =>
{
    try
    {
        var dto = await mediator.Send(new EndMeetingCommand(id));
        return Results.Ok(dto);
    }
    catch (InvalidOperationException ex) { return Results.NotFound(new { error = ex.Message }); }
});

meetings.MapPost("/{id:guid}/audio", async (Guid id, HttpRequest req, ISpeechToTextService stt,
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

memory.MapPost("", async (UpsertMemoryRequest body, IMediator mediator,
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

memory.MapPost("/search", async (SearchMemoryRequest body, IMediator mediator) =>
{
    var items = await mediator.Send(new SearchMemoryQuery(body));
    return Results.Ok(items);
});

var hub = app.MapHub<MeetingHub>("/hubs/meeting");
if (requireAuth && !string.IsNullOrWhiteSpace(oidcAuthority))
{
    hub.RequireAuthorization();
}

app.Run();

public partial class Program;
