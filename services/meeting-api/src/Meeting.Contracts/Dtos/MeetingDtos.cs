namespace Meeting.Contracts.Dtos;

public sealed record CreateMeetingRequest(
    string? Title,
    string Platform,
    string? ExternalMeetingUrl,
    string? Locale,
    string? TenantId,
    string? SelfDisplayName,
    IReadOnlyList<string>? SelfAliases,
    bool ConsentCaptured,
    bool Demo);

public sealed record AppendTranscriptRequest(
    Guid MeetingId,
    string Text,
    string? SpeakerLabel,
    bool IsFinal,
    double? Confidence);

public sealed record AskRequest(Guid MeetingId, string Question);

public sealed record JoinBotRequest(Guid MeetingId, string Platform, string MeetingUrl);

public sealed record UpsertMemoryRequest(
    string Kind,
    string Title,
    string Content,
    string? ProjectKey,
    string? ClientKey,
    string? TenantId);

public sealed record SearchMemoryRequest(string Query, string? TenantId, int Limit = 8);

public sealed record MeetingDto(
    Guid Id,
    string Title,
    string Platform,
    string Status,
    string Locale,
    bool ConsentCaptured,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ParticipantDto> Participants,
    IReadOnlyList<UtteranceDto> Utterances,
    IReadOnlyList<InsightDto> Insights,
    NoteDocumentDto? LatestNotes);

public sealed record ParticipantDto(Guid Id, string DisplayName, bool IsSelf, IReadOnlyList<string> Aliases);
public sealed record UtteranceDto(Guid Id, string Text, string? SpeakerLabel, bool IsFinal, DateTimeOffset Timestamp);
public sealed record InsightDto(
    Guid Id,
    string Type,
    string Priority,
    string Topic,
    string Summary,
    string Evidence,
    string? Assignee,
    string? DueDateHint,
    string? ResponseTimeHint);

public sealed record NoteDocumentDto(Guid Id, int Version, string Markdown, string JsonPayload, DateTimeOffset CreatedAt);
public sealed record MemoryItemDto(Guid Id, string Kind, string Title, string Content, string? ProjectKey, string? ClientKey);
public sealed record AskResponse(string Question, IReadOnlyList<Events.AnswerOptionDto> Answers);
