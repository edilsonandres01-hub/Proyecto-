using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Meeting.Infrastructure.Persistence;

/// <summary>Design-time factory for `dotnet ef migrations`.</summary>
public sealed class MeetingDbContextFactory : IDesignTimeDbContextFactory<MeetingDbContext>
{
    public MeetingDbContext CreateDbContext(string[] args)
    {
        var raw = Environment.GetEnvironmentVariable("MEETING_DATABASE_URL")
                  ?? Environment.GetEnvironmentVariable("DATABASE_URL")
                  ?? "Host=localhost;Port=5433;Database=meeting;Username=meeting;Password=meeting";

        var cs = raw.StartsWith("postgres", StringComparison.OrdinalIgnoreCase)
            ? DependencyInjection.NormalizeNpgsql(raw)
            : raw;

        var options = new DbContextOptionsBuilder<MeetingDbContext>()
            .UseNpgsql(cs)
            .Options;
        return new MeetingDbContext(options);
    }
}
