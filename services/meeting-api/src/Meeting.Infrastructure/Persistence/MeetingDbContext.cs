using Meeting.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Meeting.Infrastructure.Persistence;

public sealed class MeetingDbContext(DbContextOptions<MeetingDbContext> options) : DbContext(options)
{
    public DbSet<MeetingSession> Meetings => Set<MeetingSession>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<Utterance> Utterances => Set<Utterance>();
    public DbSet<Insight> Insights => Set<Insight>();
    public DbSet<NoteDocument> Notes => Set<NoteDocument>();
    public DbSet<MemoryItem> MemoryItems => Set<MemoryItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MeetingSession>(e =>
        {
            e.ToTable("meetings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(300);
            e.Property(x => x.TenantId).HasMaxLength(100);
            e.HasMany(x => x.Participants).WithOne(x => x.Meeting!).HasForeignKey(x => x.MeetingId);
            e.HasMany(x => x.Utterances).WithOne(x => x.Meeting!).HasForeignKey(x => x.MeetingId);
            e.HasMany(x => x.Insights).WithOne(x => x.Meeting!).HasForeignKey(x => x.MeetingId);
            e.HasMany(x => x.Notes).WithOne(x => x.Meeting!).HasForeignKey(x => x.MeetingId);
        });

        modelBuilder.Entity<Participant>(e =>
        {
            e.ToTable("participants");
            e.Property(x => x.Aliases).HasConversion(
                v => string.Join('|', v),
                v => v.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList());
        });

        modelBuilder.Entity<Utterance>().ToTable("utterances");
        modelBuilder.Entity<Insight>().ToTable("insights");
        modelBuilder.Entity<NoteDocument>().ToTable("note_documents");

        modelBuilder.Entity<MemoryItem>(e =>
        {
            e.ToTable("memory_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(400);
            e.Ignore(x => x.Embedding); // stored via raw SQL / vector column when PG available
        });
    }
}
