namespace Meeting.Contracts.Events;

public static class MeetingTopics
{
    public const string MeetingJoined = "meeting.joined";
    public const string MeetingLeft = "meeting.left";
    public const string TranscriptPartial = "transcript.partial";
    public const string TranscriptFinal = "transcript.final";
    public const string InsightDetected = "insight.detected";
    public const string CopilotSuggestionReady = "copilot.suggestion.ready";
    public const string NotesSnapshotUpdated = "notes.snapshot.updated";
    public const string MemoryIndexed = "memory.indexed";
}

public sealed record MeetingJoinedEvent(Guid MeetingId, string Platform, string? ExternalUrl, DateTimeOffset At);
public sealed record MeetingLeftEvent(Guid MeetingId, DateTimeOffset At);

public sealed record TranscriptEvent(
    Guid MeetingId,
    Guid UtteranceId,
    string Text,
    string? SpeakerLabel,
    bool IsFinal,
    DateTimeOffset At,
    double? Confidence);

public sealed record InsightDetectedEvent(
    Guid MeetingId,
    Guid InsightId,
    string Type,
    string Priority,
    string? Destinatario,
    string Tema,
    string Summary,
    string Evidence,
    string? TiempoRespuesta,
    DateTimeOffset At);

public sealed record AnswerOptionDto(string Id, string Text, double Confidence, string Tone, IReadOnlyList<string> Evidence);

public sealed record CopilotSuggestionReadyEvent(
    Guid MeetingId,
    Guid InsightId,
    string Question,
    IReadOnlyList<AnswerOptionDto> Answers,
    DateTimeOffset At);

public sealed record NotesSnapshotUpdatedEvent(Guid MeetingId, Guid NoteId, int Version, string Markdown, DateTimeOffset At);
public sealed record MemoryIndexedEvent(Guid MemoryId, string Kind, string Title, DateTimeOffset At);
