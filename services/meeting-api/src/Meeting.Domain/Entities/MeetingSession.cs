namespace Meeting.Domain.Entities;

public enum MeetingStatus
{
    Scheduled = 0,
    Live = 1,
    Ended = 2
}

public enum MeetingPlatform
{
    Zoom = 0,
    GoogleMeet = 1,
    MicrosoftTeams = 2,
    WebRtcFallback = 3
}

public sealed class MeetingSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Reunión";
    public string TenantId { get; set; } = "default";
    public MeetingPlatform Platform { get; set; }
    public string? ExternalMeetingUrl { get; set; }
    public MeetingStatus Status { get; set; } = MeetingStatus.Scheduled;
    public string Locale { get; set; } = "es-MX";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public bool ConsentCaptured { get; set; }

    public List<Participant> Participants { get; set; } = [];
    public List<Utterance> Utterances { get; set; } = [];
    public List<Insight> Insights { get; set; } = [];
    public List<NoteDocument> Notes { get; set; } = [];
}
