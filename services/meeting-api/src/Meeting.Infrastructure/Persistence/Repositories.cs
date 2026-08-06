using Meeting.Application.Abstractions;
using Meeting.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Meeting.Infrastructure.Persistence;

public sealed class MeetingRepository(MeetingDbContext db) : IMeetingRepository
{
    public async Task<MeetingSession> AddAsync(MeetingSession meeting, CancellationToken ct = default)
    {
        db.Meetings.Add(meeting);
        await db.SaveChangesAsync(ct);
        return meeting;
    }

    public Task<MeetingSession?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Meetings
            .Include(m => m.Participants)
            .Include(m => m.Utterances)
            .Include(m => m.Insights)
            .Include(m => m.Notes)
            .FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task SaveAsync(MeetingSession meeting, CancellationToken ct = default)
    {
        db.Meetings.Update(meeting);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MeetingSession>> ListAsync(string tenantId, int take = 50, CancellationToken ct = default) =>
        await db.Meetings.AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(take)
            .ToListAsync(ct);
}

public sealed class MemoryRepository(MeetingDbContext db) : IMemoryRepository
{
    public async Task<MemoryItem> UpsertAsync(MemoryItem item, CancellationToken ct = default)
    {
        var existing = await db.MemoryItems.FirstOrDefaultAsync(
            m => m.TenantId == item.TenantId && m.Title == item.Title && m.Kind == item.Kind, ct);
        if (existing is null)
        {
            db.MemoryItems.Add(item);
            await db.SaveChangesAsync(ct);
            return item;
        }

        existing.Content = item.Content;
        existing.ProjectKey = item.ProjectKey;
        existing.ClientKey = item.ClientKey;
        existing.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<IReadOnlyList<MemoryItem>> SearchAsync(string tenantId, string query, int limit, CancellationToken ct = default)
    {
        var q = query.ToLowerInvariant();
        return await db.MemoryItems.AsNoTracking()
            .Where(m => m.TenantId == tenantId &&
                        (m.Title.ToLower().Contains(q) || m.Content.ToLower().Contains(q)))
            .OrderByDescending(m => m.UpdatedAt)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task IndexEmbeddingAsync(Guid id, float[] embedding, CancellationToken ct = default)
    {
        var item = await db.MemoryItems.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (item is null) return;
        item.Embedding = embedding;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}

/// <summary>In-memory fallback when PostgreSQL is unavailable (local/dev).</summary>
public sealed class InMemoryMeetingStore
{
    public Dictionary<Guid, MeetingSession> Meetings { get; } = new();
    public Dictionary<Guid, MemoryItem> Memory { get; } = new();
}

public sealed class InMemoryMeetingRepository(InMemoryMeetingStore store) : IMeetingRepository
{
    public Task<MeetingSession> AddAsync(MeetingSession meeting, CancellationToken ct = default)
    {
        store.Meetings[meeting.Id] = Clone(meeting);
        return Task.FromResult(Clone(meeting));
    }

    public Task<MeetingSession?> GetAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(store.Meetings.TryGetValue(id, out var m) ? Clone(m) : null);

    public Task SaveAsync(MeetingSession meeting, CancellationToken ct = default)
    {
        store.Meetings[meeting.Id] = Clone(meeting);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MeetingSession>> ListAsync(string tenantId, int take = 50, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MeetingSession>>(
            store.Meetings.Values.Where(m => m.TenantId == tenantId).OrderByDescending(m => m.CreatedAt).Take(take)
                .Select(Clone).ToList());

    private static MeetingSession Clone(MeetingSession m) =>
        new()
        {
            Id = m.Id,
            Title = m.Title,
            TenantId = m.TenantId,
            Platform = m.Platform,
            ExternalMeetingUrl = m.ExternalMeetingUrl,
            Status = m.Status,
            Locale = m.Locale,
            CreatedAt = m.CreatedAt,
            StartedAt = m.StartedAt,
            EndedAt = m.EndedAt,
            ConsentCaptured = m.ConsentCaptured,
            Participants = m.Participants.Select(p => new Participant
            {
                Id = p.Id, MeetingId = p.MeetingId, DisplayName = p.DisplayName, Email = p.Email,
                ExternalId = p.ExternalId, IsSelf = p.IsSelf, Aliases = [..p.Aliases]
            }).ToList(),
            Utterances = m.Utterances.Select(u => new Utterance
            {
                Id = u.Id, MeetingId = u.MeetingId, ParticipantId = u.ParticipantId, SpeakerLabel = u.SpeakerLabel,
                Text = u.Text, IsFinal = u.IsFinal, Timestamp = u.Timestamp, Confidence = u.Confidence
            }).ToList(),
            Insights = m.Insights.Select(i => new Insight
            {
                Id = i.Id, MeetingId = i.MeetingId, Type = i.Type, Priority = i.Priority, Topic = i.Topic,
                Summary = i.Summary, Evidence = i.Evidence, Assignee = i.Assignee, DueDateHint = i.DueDateHint,
                ResponseTimeHint = i.ResponseTimeHint, CreatedAt = i.CreatedAt, SourceUtteranceId = i.SourceUtteranceId
            }).ToList(),
            Notes = m.Notes.Select(n => new NoteDocument
            {
                Id = n.Id, MeetingId = n.MeetingId, Markdown = n.Markdown, JsonPayload = n.JsonPayload,
                Version = n.Version, CreatedAt = n.CreatedAt
            }).ToList()
        };
}

public sealed class InMemoryMemoryRepository(InMemoryMeetingStore store) : IMemoryRepository
{
    public Task<MemoryItem> UpsertAsync(MemoryItem item, CancellationToken ct = default)
    {
        var existing = store.Memory.Values.FirstOrDefault(m =>
            m.TenantId == item.TenantId && m.Title == item.Title && m.Kind == item.Kind);
        if (existing is null)
        {
            store.Memory[item.Id] = item;
            return Task.FromResult(item);
        }

        existing.Content = item.Content;
        existing.ProjectKey = item.ProjectKey;
        existing.ClientKey = item.ClientKey;
        existing.UpdatedAt = DateTimeOffset.UtcNow;
        return Task.FromResult(existing);
    }

    public Task<IReadOnlyList<MemoryItem>> SearchAsync(string tenantId, string query, int limit, CancellationToken ct = default)
    {
        var q = query.ToLowerInvariant();
        IReadOnlyList<MemoryItem> result = store.Memory.Values
            .Where(m => m.TenantId == tenantId &&
                        (m.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                         m.Content.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(m => m.UpdatedAt)
            .Take(limit)
            .ToList();
        return Task.FromResult(result);
    }

    public Task IndexEmbeddingAsync(Guid id, float[] embedding, CancellationToken ct = default)
    {
        if (store.Memory.TryGetValue(id, out var item)) item.Embedding = embedding;
        return Task.CompletedTask;
    }
}
