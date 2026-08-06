namespace Meeting.Domain.Entities;

public sealed class Utterance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MeetingId { get; set; }
    public Guid? ParticipantId { get; set; }
    public string? SpeakerLabel { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsFinal { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public double? Confidence { get; set; }

    public MeetingSession? Meeting { get; set; }
}
