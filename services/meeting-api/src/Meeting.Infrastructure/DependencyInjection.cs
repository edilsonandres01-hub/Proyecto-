using Meeting.Application.Abstractions;
using Meeting.Infrastructure.Ai;
using Meeting.Infrastructure.Bots;
using Meeting.Infrastructure.Media;
using Meeting.Infrastructure.Messaging;
using Meeting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Meeting.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMeetingInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryMeetingStore>();
        services.AddSingleton<InMemoryEventBus>();
        services.AddSingleton<KafkaEventBus>();
        services.AddSingleton<IEventBus, CompositeEventBus>();

        var pg = Environment.GetEnvironmentVariable("MEETING_DATABASE_URL")
                 ?? Environment.GetEnvironmentVariable("DATABASE_URL");
        var isProduction = IsProduction();
        var usePostgres = !string.IsNullOrWhiteSpace(pg)
                          && (pg.Contains("postgres", StringComparison.OrdinalIgnoreCase)
                              || pg.Contains("Host=", StringComparison.OrdinalIgnoreCase));

        if (isProduction && !usePostgres)
        {
            throw new InvalidOperationException(
                "Production requires MEETING_DATABASE_URL (Postgres). In-memory store is disabled.");
        }

        if (usePostgres)
        {
            services.AddDbContext<MeetingDbContext>(o => o.UseNpgsql(NormalizeNpgsql(pg!)));
            services.AddScoped<IMeetingRepository, MeetingRepository>();
            services.AddScoped<IMemoryRepository, MemoryRepository>();
        }
        else
        {
            services.AddSingleton<IMeetingRepository, InMemoryMeetingRepository>();
            services.AddSingleton<IMemoryRepository, InMemoryMemoryRepository>();
        }

        services.AddHttpClient("zoom");
        services.AddHttpClient("deepgram");
        services.AddHttpClient("openai");
        services.AddHttpClient("elasticsearch");

        services.AddSingleton<IMeetingBotAdapter, ZoomMeetingBotAdapter>();
        services.AddSingleton<IMeetingBotAdapter, GoogleMeetBotAdapter>();
        services.AddSingleton<IMeetingBotAdapter, TeamsMeetingBotAdapter>();
        services.AddSingleton<IMeetingBotAdapter, WebRtcFallbackBotAdapter>();

        services.AddSingleton<IAudioNormalizer, FfmpegAudioNormalizer>();
        services.AddSingleton<ISpeechToTextService, DeepgramSpeechToText>();
        services.AddSingleton<IChatModel, OpenAiCompatibleChatModel>();
        services.AddSingleton<IEmbeddingService, HashEmbeddingService>();
        services.AddSingleton<IAnswerCopilot, ExtractiveAnswerCopilot>();
        services.AddSingleton<Search.ISearchIndexer, Search.ElasticsearchMemoryIndexer>();
        services.AddSingleton<Search.RedisSessionCache>();

        return services;
    }

    private static bool IsProduction()
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                  ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                  ?? "Production";
        return string.Equals(env, "Production", StringComparison.OrdinalIgnoreCase);
    }

    internal static string NormalizeNpgsql(string url)
    {
        if (url.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(url);
            var userInfo = uri.UserInfo.Split(':');
            var user = Uri.UnescapeDataString(userInfo[0]);
            var pass = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
            var db = uri.AbsolutePath.Trim('/');
            return $"Host={uri.Host};Port={(uri.Port > 0 ? uri.Port : 5432)};Database={db};Username={user};Password={pass}";
        }

        return url;
    }
}
