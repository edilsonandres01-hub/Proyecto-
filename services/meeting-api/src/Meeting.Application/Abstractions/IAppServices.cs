using Meeting.Contracts.Dtos;
using Meeting.Contracts.Events;
using Meeting.Domain.Entities;

namespace Meeting.Application.Abstractions;

public interface IMeetingRepository
{
    Task<MeetingSession> AddAsync(MeetingSession meeting, CancellationToken ct = default);
    Task<MeetingSession?> GetAsync(Guid id, CancellationToken ct = default);
    Task SaveAsync(MeetingSession meeting, CancellationToken ct = default);
    Task<IReadOnlyList<MeetingSession>> ListAsync(string tenantId, int take = 50, CancellationToken ct = default);
}

public interface IMemoryRepository
{
    Task<MemoryItem> UpsertAsync(MemoryItem item, CancellationToken ct = default);
    Task<IReadOnlyList<MemoryItem>> SearchAsync(string tenantId, string query, int limit, CancellationToken ct = default);
    Task IndexEmbeddingAsync(Guid id, float[] embedding, CancellationToken ct = default);
}

public interface IEventBus
{
    Task PublishAsync<T>(string topic, T payload, CancellationToken ct = default);
}

public interface IMeetingNotifier
{
    Task TranscriptAsync(Guid meetingId, TranscriptEvent ev, CancellationToken ct = default);
    Task InsightAsync(Guid meetingId, InsightDetectedEvent ev, CancellationToken ct = default);
    Task CopilotAsync(Guid meetingId, CopilotSuggestionReadyEvent ev, CancellationToken ct = default);
    Task NotesAsync(Guid meetingId, NotesSnapshotUpdatedEvent ev, CancellationToken ct = default);
}

public interface IMeetingBotAdapter
{
    MeetingPlatform Platform { get; }
    Task<BotJoinResult> JoinAsync(Guid meetingId, string meetingUrl, CancellationToken ct = default);
    Task LeaveAsync(Guid meetingId, CancellationToken ct = default);
}

public sealed record BotJoinResult(bool Joined, string Message, string? ExternalSessionId);

public interface ISpeechToTextService
{
    Task<IReadOnlyList<TranscriptChunk>> TranscribeAsync(Stream audio, string locale, CancellationToken ct = default);
    IAsyncEnumerable<TranscriptChunk> StreamAsync(Stream audio, string locale, CancellationToken ct = default);
}

public sealed record TranscriptChunk(string Text, bool IsFinal, string? SpeakerLabel, double? Confidence);

public interface IChatModel
{
    Task<string> CompleteAsync(string system, string user, CancellationToken ct = default);
}

public interface IEmbeddingService
{
    Task<float[]> EmbedAsync(string text, CancellationToken ct = default);
}

public interface IAnswerCopilot
{
    Task<AskResponse> SuggestAsync(MeetingSession meeting, string question, CancellationToken ct = default);
}

public interface IAudioNormalizer
{
    Task<Stream> NormalizeAsync(Stream input, CancellationToken ct = default);
}
