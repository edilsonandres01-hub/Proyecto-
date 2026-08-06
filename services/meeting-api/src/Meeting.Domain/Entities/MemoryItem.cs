namespace Meeting.Domain.Entities;

public enum MemoryKind
{
    Contract = 0,
    Client = 1,
    Project = 2,
    Module = 3,
    PriorMeeting = 4,
    Conversation = 5
}

public sealed class MemoryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TenantId { get; set; } = "default";
    public MemoryKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? ProjectKey { get; set; }
    public string? ClientKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public float[]? Embedding { get; set; }
}
