using MediatR;
using Meeting.Application.Abstractions;
using Meeting.Contracts.Dtos;
using Meeting.Contracts.Events;
using Meeting.Domain.Entities;
using Meeting.Domain.Services;

namespace Meeting.Application.Meetings;

public sealed record CreateMeetingCommand(CreateMeetingRequest Request) : IRequest<MeetingDto>;
public sealed record GetMeetingQuery(Guid Id) : IRequest<MeetingDto?>;
public sealed record AppendTranscriptCommand(AppendTranscriptRequest Request) : IRequest<MeetingDto>;
public sealed record AskMeetingCommand(AskRequest Request) : IRequest<AskResponse>;
public sealed record JoinBotCommand(JoinBotRequest Request) : IRequest<BotJoinResult>;
public sealed record GenerateMinutesCommand(Guid MeetingId) : IRequest<NoteDocumentDto>;
public sealed record UpsertMemoryCommand(UpsertMemoryRequest Request) : IRequest<MemoryItemDto>;
public sealed record SearchMemoryQuery(SearchMemoryRequest Request) : IRequest<IReadOnlyList<MemoryItemDto>>;
public sealed record EndMeetingCommand(Guid MeetingId) : IRequest<MeetingDto>;

public static class MeetingMapper
{
    public static MeetingDto ToDto(MeetingSession m)
    {
        var latest = m.Notes.OrderByDescending(n => n.Version).FirstOrDefault();
        return new MeetingDto(
            m.Id,
            m.Title,
            m.Platform.ToString(),
            m.Status.ToString(),
            m.Locale,
            m.ConsentCaptured,
            m.CreatedAt,
            m.Participants.Select(p => new ParticipantDto(p.Id, p.DisplayName, p.IsSelf, p.Aliases)).ToList(),
            m.Utterances.OrderBy(u => u.Timestamp).Select(u =>
                new UtteranceDto(u.Id, u.Text, u.SpeakerLabel, u.IsFinal, u.Timestamp)).ToList(),
            m.Insights.OrderByDescending(i => i.CreatedAt).Select(i =>
                new InsightDto(i.Id, i.Type.ToString(), i.Priority.ToString(), i.Topic, i.Summary, i.Evidence,
                    i.Assignee, i.DueDateHint, i.ResponseTimeHint)).ToList(),
            latest is null ? null : new NoteDocumentDto(latest.Id, latest.Version, latest.Markdown, latest.JsonPayload, latest.CreatedAt));
    }

    public static MeetingPlatform ParsePlatform(string platform) =>
        Enum.TryParse<MeetingPlatform>(platform, true, out var p) ? p : MeetingPlatform.WebRtcFallback;

    public static MemoryKind ParseMemoryKind(string kind) =>
        Enum.TryParse<MemoryKind>(kind, true, out var k) ? k : MemoryKind.Conversation;
}

public sealed class CreateMeetingHandler(IMeetingRepository repo, IEventBus bus) : IRequestHandler<CreateMeetingCommand, MeetingDto>
{
    public async Task<MeetingDto> Handle(CreateMeetingCommand request, CancellationToken cancellationToken)
    {
        var r = request.Request;
        DemoMode.EnsureDemoAllowed(r.Demo);

        var meeting = new MeetingSession
        {
            Title = string.IsNullOrWhiteSpace(r.Title) ? (r.Demo ? "Demo — Meeting Copilot" : "Reunión") : r.Title!,
            Platform = MeetingMapper.ParsePlatform(r.Platform),
            ExternalMeetingUrl = r.ExternalMeetingUrl,
            Locale = r.Locale ?? "es-MX",
            TenantId = r.TenantId ?? "default",
            ConsentCaptured = r.ConsentCaptured,
            Status = MeetingStatus.Live,
            StartedAt = DateTimeOffset.UtcNow
        };

        meeting.Participants.Add(new Participant
        {
            MeetingId = meeting.Id,
            DisplayName = string.IsNullOrWhiteSpace(r.SelfDisplayName) ? "Host" : r.SelfDisplayName!,
            IsSelf = true,
            Aliases = r.SelfAliases?.ToList() ?? []
        });

        // Scripted transcript is only for ALLOW_DEMO_MODE non-Production (tests / local fixtures).
        if (r.Demo && DemoMode.IsAllowed())
        {
            foreach (var line in DemoScript.Lines)
            {
                var u = new Utterance
                {
                    MeetingId = meeting.Id,
                    Text = line.Text,
                    SpeakerLabel = line.Speaker,
                    IsFinal = true,
                    Timestamp = DateTimeOffset.UtcNow
                };
                meeting.Utterances.Add(u);
                meeting.Insights.AddRange(InsightHeuristics.Extract(meeting.Id, line.Text, u.Id, line.Speaker));
            }

            var notes = MinutesBuilder.Build(meeting, meeting.Insights);
            meeting.Notes.Add(notes);
        }

        await repo.AddAsync(meeting, cancellationToken);
        await bus.PublishAsync(MeetingTopics.MeetingJoined,
            new MeetingJoinedEvent(meeting.Id, meeting.Platform.ToString(), meeting.ExternalMeetingUrl, DateTimeOffset.UtcNow),
            cancellationToken);

        return MeetingMapper.ToDto(meeting);
    }
}

public sealed class GetMeetingHandler(IMeetingRepository repo) : IRequestHandler<GetMeetingQuery, MeetingDto?>
{
    public async Task<MeetingDto?> Handle(GetMeetingQuery request, CancellationToken cancellationToken)
    {
        var m = await repo.GetAsync(request.Id, cancellationToken);
        return m is null ? null : MeetingMapper.ToDto(m);
    }
}

public sealed class AppendTranscriptHandler(
    IMeetingRepository repo,
    IEventBus bus,
    IMeetingNotifier notifier,
    IAnswerCopilot copilot) : IRequestHandler<AppendTranscriptCommand, MeetingDto>
{
    public async Task<MeetingDto> Handle(AppendTranscriptCommand request, CancellationToken cancellationToken)
    {
        var r = request.Request;
        var meeting = await repo.GetAsync(r.MeetingId, cancellationToken)
                      ?? throw new InvalidOperationException("Meeting not found");

        var utterance = new Utterance
        {
            MeetingId = meeting.Id,
            Text = r.Text.Trim(),
            SpeakerLabel = r.SpeakerLabel,
            IsFinal = r.IsFinal,
            Confidence = r.Confidence,
            Timestamp = DateTimeOffset.UtcNow
        };
        meeting.Utterances.Add(utterance);

        var transcriptEv = new TranscriptEvent(meeting.Id, utterance.Id, utterance.Text, utterance.SpeakerLabel,
            utterance.IsFinal, utterance.Timestamp, utterance.Confidence);
        await bus.PublishAsync(utterance.IsFinal ? MeetingTopics.TranscriptFinal : MeetingTopics.TranscriptPartial,
            transcriptEv, cancellationToken);
        await notifier.TranscriptAsync(meeting.Id, transcriptEv, cancellationToken);

        if (utterance.IsFinal)
        {
            var extracted = InsightHeuristics.Extract(meeting.Id, utterance.Text, utterance.Id, utterance.SpeakerLabel);
            var self = meeting.Participants.FirstOrDefault(p => p.IsSelf);

            foreach (var insight in extracted)
            {
                meeting.Insights.Add(insight);
                var ev = new InsightDetectedEvent(
                    meeting.Id, insight.Id, insight.Type.ToString(), insight.Priority.ToString(),
                    insight.Assignee, insight.Topic, insight.Summary, insight.Evidence,
                    insight.ResponseTimeHint, insight.CreatedAt);
                await bus.PublishAsync(MeetingTopics.InsightDetected, ev, cancellationToken);
                await notifier.InsightAsync(meeting.Id, ev, cancellationToken);

                if (self is not null && InsightHeuristics.IsDirectedAt(insight, self))
                {
                    var ask = await copilot.SuggestAsync(meeting, insight.Summary, cancellationToken);
                    var copilotEv = new CopilotSuggestionReadyEvent(
                        meeting.Id, insight.Id, ask.Question, ask.Answers, DateTimeOffset.UtcNow);
                    await bus.PublishAsync(MeetingTopics.CopilotSuggestionReady, copilotEv, cancellationToken);
                    await notifier.CopilotAsync(meeting.Id, copilotEv, cancellationToken);
                }
            }

            if (meeting.Utterances.Count(u => u.IsFinal) % 3 == 0)
            {
                var notes = MinutesBuilder.Build(meeting, meeting.Insights);
                meeting.Notes.Add(notes);
                var notesEv = new NotesSnapshotUpdatedEvent(meeting.Id, notes.Id, notes.Version, notes.Markdown,
                    notes.CreatedAt);
                await bus.PublishAsync(MeetingTopics.NotesSnapshotUpdated, notesEv, cancellationToken);
                await notifier.NotesAsync(meeting.Id, notesEv, cancellationToken);
            }
        }

        await repo.SaveAsync(meeting, cancellationToken);
        return MeetingMapper.ToDto(meeting);
    }
}

public sealed class AskMeetingHandler(IMeetingRepository repo, IAnswerCopilot copilot)
    : IRequestHandler<AskMeetingCommand, AskResponse>
{
    public async Task<AskResponse> Handle(AskMeetingCommand request, CancellationToken cancellationToken)
    {
        var meeting = await repo.GetAsync(request.Request.MeetingId, cancellationToken)
                      ?? throw new InvalidOperationException("Meeting not found");
        return await copilot.SuggestAsync(meeting, request.Request.Question, cancellationToken);
    }
}

public sealed class JoinBotHandler(
    IMeetingRepository repo,
    IEnumerable<IMeetingBotAdapter> adapters,
    IEventBus bus) : IRequestHandler<JoinBotCommand, BotJoinResult>
{
    public async Task<BotJoinResult> Handle(JoinBotCommand request, CancellationToken cancellationToken)
    {
        var meeting = await repo.GetAsync(request.Request.MeetingId, cancellationToken)
                      ?? throw new InvalidOperationException("Meeting not found");
        if (!meeting.ConsentCaptured)
            throw new InvalidOperationException("Recording consent required before bot join");

        var platform = MeetingMapper.ParsePlatform(request.Request.Platform);
        var adapter = adapters.FirstOrDefault(a => a.Platform == platform)
                      ?? throw new InvalidOperationException($"No adapter for {platform}");

        meeting.Platform = platform;
        meeting.ExternalMeetingUrl = request.Request.MeetingUrl;
        meeting.Status = MeetingStatus.Live;
        meeting.StartedAt ??= DateTimeOffset.UtcNow;
        await repo.SaveAsync(meeting, cancellationToken);

        var result = await adapter.JoinAsync(meeting.Id, request.Request.MeetingUrl, cancellationToken);
        await bus.PublishAsync(MeetingTopics.MeetingJoined,
            new MeetingJoinedEvent(meeting.Id, platform.ToString(), request.Request.MeetingUrl, DateTimeOffset.UtcNow),
            cancellationToken);
        return result;
    }
}

public sealed class GenerateMinutesHandler(IMeetingRepository repo, IEventBus bus, IMeetingNotifier notifier)
    : IRequestHandler<GenerateMinutesCommand, NoteDocumentDto>
{
    public async Task<NoteDocumentDto> Handle(GenerateMinutesCommand request, CancellationToken cancellationToken)
    {
        var meeting = await repo.GetAsync(request.MeetingId, cancellationToken)
                      ?? throw new InvalidOperationException("Meeting not found");
        var notes = MinutesBuilder.Build(meeting, meeting.Insights);
        meeting.Notes.Add(notes);
        await repo.SaveAsync(meeting, cancellationToken);

        var ev = new NotesSnapshotUpdatedEvent(meeting.Id, notes.Id, notes.Version, notes.Markdown, notes.CreatedAt);
        await bus.PublishAsync(MeetingTopics.NotesSnapshotUpdated, ev, cancellationToken);
        await notifier.NotesAsync(meeting.Id, ev, cancellationToken);
        return new NoteDocumentDto(notes.Id, notes.Version, notes.Markdown, notes.JsonPayload, notes.CreatedAt);
    }
}

public sealed class UpsertMemoryHandler(IMemoryRepository memory, IEmbeddingService embeddings, IEventBus bus)
    : IRequestHandler<UpsertMemoryCommand, MemoryItemDto>
{
    public async Task<MemoryItemDto> Handle(UpsertMemoryCommand request, CancellationToken cancellationToken)
    {
        var r = request.Request;
        var item = new MemoryItem
        {
            TenantId = r.TenantId ?? "default",
            Kind = MeetingMapper.ParseMemoryKind(r.Kind),
            Title = r.Title,
            Content = r.Content,
            ProjectKey = r.ProjectKey,
            ClientKey = r.ClientKey
        };
        item = await memory.UpsertAsync(item, cancellationToken);
        var vector = await embeddings.EmbedAsync($"{item.Title}\n{item.Content}", cancellationToken);
        await memory.IndexEmbeddingAsync(item.Id, vector, cancellationToken);
        await bus.PublishAsync(MeetingTopics.MemoryIndexed,
            new MemoryIndexedEvent(item.Id, item.Kind.ToString(), item.Title, DateTimeOffset.UtcNow), cancellationToken);
        return new MemoryItemDto(item.Id, item.Kind.ToString(), item.Title, item.Content, item.ProjectKey, item.ClientKey);
    }
}

public sealed class SearchMemoryHandler(IMemoryRepository memory) : IRequestHandler<SearchMemoryQuery, IReadOnlyList<MemoryItemDto>>
{
    public async Task<IReadOnlyList<MemoryItemDto>> Handle(SearchMemoryQuery request, CancellationToken cancellationToken)
    {
        var items = await memory.SearchAsync(request.Request.TenantId ?? "default", request.Request.Query,
            request.Request.Limit, cancellationToken);
        return items.Select(i => new MemoryItemDto(i.Id, i.Kind.ToString(), i.Title, i.Content, i.ProjectKey, i.ClientKey))
            .ToList();
    }
}

public sealed class EndMeetingHandler(IMeetingRepository repo, IEventBus bus) : IRequestHandler<EndMeetingCommand, MeetingDto>
{
    public async Task<MeetingDto> Handle(EndMeetingCommand request, CancellationToken cancellationToken)
    {
        var meeting = await repo.GetAsync(request.MeetingId, cancellationToken)
                      ?? throw new InvalidOperationException("Meeting not found");
        meeting.Status = MeetingStatus.Ended;
        meeting.EndedAt = DateTimeOffset.UtcNow;
        if (meeting.Notes.Count == 0)
        {
            meeting.Notes.Add(MinutesBuilder.Build(meeting, meeting.Insights));
        }

        await repo.SaveAsync(meeting, cancellationToken);
        await bus.PublishAsync(MeetingTopics.MeetingLeft, new MeetingLeftEvent(meeting.Id, DateTimeOffset.UtcNow),
            cancellationToken);
        return MeetingMapper.ToDto(meeting);
    }
}

public static class DemoScript
{
    public static readonly (string Speaker, string Text)[] Lines =
    [
        ("Host", "Buenos días. Decidimos lanzar el piloto de Meeting Copilot con el equipo de ventas en México."),
        ("María", "María se compromete a enviar la lista de cuentas antes del miércoles."),
        ("Host", "Riesgo: si Meta rechaza el template HSM, retrasamos el go-live."),
        ("Host", "Andrés, ¿cuándo estará listo el módulo de QA?"),
        ("Luis", "Luis: el presupuesto aprobado es de 15 mil pesos para abril."),
        ("Host", "Acordamos la siguiente revisión el jueves a las 10."),
        ("Host", "¿Cuándo estará listo el despliegue?")
    ];
}
