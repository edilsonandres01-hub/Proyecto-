namespace Meeting.Domain.Entities;

public enum InsightType
{
    Decision = 0,
    Task = 1,
    Risk = 2,
    Agreement = 3,
    DirectedQuestion = 4,
    Date = 5,
    Highlight = 6
}

public enum InsightPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Immediate = 3
}

public sealed class Insight
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MeetingId { get; set; }
    public InsightType Type { get; set; }
    public InsightPriority Priority { get; set; } = InsightPriority.Medium;
    public string Topic { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Evidence { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public string? DueDateHint { get; set; }
    public string? ResponseTimeHint { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? SourceUtteranceId { get; set; }

    public MeetingSession? Meeting { get; set; }
}
