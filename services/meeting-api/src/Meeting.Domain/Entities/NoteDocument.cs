namespace Meeting.Domain.Entities;

public sealed class NoteDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MeetingId { get; set; }
    public string Markdown { get; set; } = string.Empty;
    public string JsonPayload { get; set; } = "{}";
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public MeetingSession? Meeting { get; set; }
}
