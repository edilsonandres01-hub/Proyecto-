namespace Meeting.Domain.Entities;

public sealed class Participant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MeetingId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? ExternalId { get; set; }
    public bool IsSelf { get; set; }
    public List<string> Aliases { get; set; } = [];

    public MeetingSession? Meeting { get; set; }
}
