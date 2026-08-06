using FluentAssertions;
using Meeting.Application.Abstractions;
using Meeting.Application.Meetings;
using Meeting.Contracts.Dtos;
using Meeting.Contracts.Events;
using Meeting.Domain.Entities;
using Meeting.Infrastructure.Ai;
using Meeting.Infrastructure.Messaging;
using Meeting.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MediatR;

namespace Meeting.Application.Tests;

public class MeetingFlowTests
{
    private static IMediator BuildMediator()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMeetingApplication();
        services.AddSingleton<InMemoryMeetingStore>();
        services.AddSingleton<IMeetingRepository, InMemoryMeetingRepository>();
        services.AddSingleton<IMemoryRepository, InMemoryMemoryRepository>();
        services.AddSingleton<InMemoryEventBus>();
        services.AddSingleton<IEventBus>(sp => sp.GetRequiredService<InMemoryEventBus>());
        services.AddSingleton<IMeetingNotifier, NoopNotifier>();
        services.AddSingleton<IChatModel, NullChat>();
        services.AddSingleton<IEmbeddingService, HashEmbeddingService>();
        services.AddSingleton<IAnswerCopilot, ExtractiveAnswerCopilot>();
        return services.BuildServiceProvider().GetRequiredService<IMediator>();
    }

    [Fact]
    public async Task Demo_meeting_extracts_directed_question_and_answers()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        Environment.SetEnvironmentVariable("ALLOW_DEMO_MODE", "true");

        var mediator = BuildMediator();
        var meeting = await mediator.Send(new CreateMeetingCommand(new CreateMeetingRequest(
            "Demo", "WebRtcFallback", null, "es-MX", "default", "Andrés", ["Andres"], true, true)));

        meeting.Insights.Should().Contain(i => i.Type == "DirectedQuestion");
        meeting.LatestNotes.Should().NotBeNull();

        var ask = await mediator.Send(new AskMeetingCommand(new AskRequest(meeting.Id, "¿Cuál es el presupuesto?")));
        ask.Answers.Should().HaveCountGreaterThanOrEqualTo(2);
        ask.Answers.Select(a => a.Text).Should().Contain(t => t.Contains("15 mil", StringComparison.OrdinalIgnoreCase)
                                                               || t.Contains("presupuesto", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Demo_is_rejected_when_not_allowed()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
        Environment.SetEnvironmentVariable("ALLOW_DEMO_MODE", "true");

        var mediator = BuildMediator();
        var act = async () => await mediator.Send(new CreateMeetingCommand(new CreateMeetingRequest(
            "Demo", "WebRtcFallback", null, "es-MX", "default", "Andrés", ["Andres"], true, true)));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Demo mode is disabled*");

        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        Environment.SetEnvironmentVariable("ALLOW_DEMO_MODE", null);
    }

    [Fact]
    public async Task Append_transcript_triggers_copilot_for_self()
    {
        var mediator = BuildMediator();
        var meeting = await mediator.Send(new CreateMeetingCommand(new CreateMeetingRequest(
            "Live", "Zoom", null, "es-MX", "default", "Andrés", ["Andres"], true, false)));

        var updated = await mediator.Send(new AppendTranscriptCommand(new AppendTranscriptRequest(
            meeting.Id, "Andrés, ¿cuándo estará listo el módulo de QA?", "Host", true, 0.9)));

        updated.Insights.Should().Contain(i => i.Type == "DirectedQuestion" && i.Assignee != null);
    }

    private sealed class NoopNotifier : IMeetingNotifier
    {
        public Task TranscriptAsync(Guid meetingId, TranscriptEvent ev, CancellationToken ct = default) => Task.CompletedTask;
        public Task InsightAsync(Guid meetingId, InsightDetectedEvent ev, CancellationToken ct = default) => Task.CompletedTask;
        public Task CopilotAsync(Guid meetingId, CopilotSuggestionReadyEvent ev, CancellationToken ct = default) => Task.CompletedTask;
        public Task NotesAsync(Guid meetingId, NotesSnapshotUpdatedEvent ev, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class NullChat : IChatModel
    {
        public Task<string> CompleteAsync(string system, string user, CancellationToken ct = default) =>
            Task.FromResult(string.Empty);
    }
}
