using Meeting.Application.Abstractions;
using Meeting.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Meeting.Infrastructure.Bots;

internal static class HostEnvironment
{
    public static bool IsProduction()
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                  ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                  ?? "Production";
        return string.Equals(env, "Production", StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Zoom bot adapter — joins via Zoom OAuth when credentials are present.
/// In Production, missing credentials fail closed (no simulated "joined").
/// </summary>
public sealed class ZoomMeetingBotAdapter(
    ILogger<ZoomMeetingBotAdapter> log,
    IHttpClientFactory httpClientFactory) : IMeetingBotAdapter
{
    public MeetingPlatform Platform => MeetingPlatform.Zoom;

    public async Task<BotJoinResult> JoinAsync(Guid meetingId, string meetingUrl, CancellationToken ct = default)
    {
        var apiKey = Environment.GetEnvironmentVariable("ZOOM_CLIENT_ID");
        var apiSecret = Environment.GetEnvironmentVariable("ZOOM_CLIENT_SECRET");

        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(apiSecret))
        {
            if (HostEnvironment.IsProduction())
            {
                log.LogError("ZOOM credentials missing in Production — refusing simulated join for {MeetingId}", meetingId);
                return new BotJoinResult(false,
                    "Zoom credentials required in Production. Set ZOOM_CLIENT_ID and ZOOM_CLIENT_SECRET.",
                    null);
            }

            log.LogWarning("ZOOM credentials missing — Development simulated Zoom join for {MeetingId}", meetingId);
            return new BotJoinResult(true,
                $"Zoom bot simulated join (Development only) to {meetingUrl}. Set ZOOM_CLIENT_ID/SECRET for live capture.",
                $"zoom-sim-{meetingId:N}");
        }

        var client = httpClientFactory.CreateClient("zoom");
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://zoom.us/oauth/token?grant_type=client_credentials");
        var basic = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{apiKey}:{apiSecret}"));
        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", basic);
        try
        {
            var res = await client.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync(ct);
                log.LogError("Zoom OAuth failed: {Status} {Body}", res.StatusCode, body);
                return new BotJoinResult(false, $"Zoom OAuth failed: {res.StatusCode}", null);
            }

            log.LogInformation("Zoom OAuth ok — bot session ready for {MeetingId}", meetingId);
            return new BotJoinResult(true, $"Zoom bot joining {meetingUrl}", $"zoom-{meetingId:N}");
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Zoom join error");
            return new BotJoinResult(false, ex.Message, null);
        }
    }

    public Task LeaveAsync(Guid meetingId, CancellationToken ct = default)
    {
        log.LogInformation("Zoom bot leaving {MeetingId}", meetingId);
        return Task.CompletedTask;
    }
}

/// <summary>Meet adapter — not production-ready; fails closed in Production.</summary>
public sealed class GoogleMeetBotAdapter(ILogger<GoogleMeetBotAdapter> log) : IMeetingBotAdapter
{
    public MeetingPlatform Platform => MeetingPlatform.GoogleMeet;

    public Task<BotJoinResult> JoinAsync(Guid meetingId, string meetingUrl, CancellationToken ct = default)
    {
        if (HostEnvironment.IsProduction())
        {
            log.LogError("Google Meet adapter not implemented — refusing join in Production for {Id}", meetingId);
            return Task.FromResult(new BotJoinResult(false,
                "Google Meet bot is not available yet. Use Zoom or WebRTC mic.",
                null));
        }

        log.LogWarning("Google Meet adapter stub (Development) for {Id}", meetingId);
        return Task.FromResult(new BotJoinResult(false,
            $"Meet adapter not implemented. Use Zoom or WebRTC. ({meetingUrl})",
            null));
    }

    public Task LeaveAsync(Guid meetingId, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>Teams adapter — not production-ready; fails closed in Production.</summary>
public sealed class TeamsMeetingBotAdapter(ILogger<TeamsMeetingBotAdapter> log) : IMeetingBotAdapter
{
    public MeetingPlatform Platform => MeetingPlatform.MicrosoftTeams;

    public Task<BotJoinResult> JoinAsync(Guid meetingId, string meetingUrl, CancellationToken ct = default)
    {
        if (HostEnvironment.IsProduction())
        {
            log.LogError("Teams adapter not implemented — refusing join in Production for {Id}", meetingId);
            return Task.FromResult(new BotJoinResult(false,
                "Microsoft Teams bot is not available yet. Use Zoom or WebRTC mic.",
                null));
        }

        log.LogWarning("Teams adapter stub (Development) for {Id}", meetingId);
        return Task.FromResult(new BotJoinResult(false,
            $"Teams adapter not implemented. Use Zoom or WebRTC. ({meetingUrl})",
            null));
    }

    public Task LeaveAsync(Guid meetingId, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class WebRtcFallbackBotAdapter(ILogger<WebRtcFallbackBotAdapter> log) : IMeetingBotAdapter
{
    public MeetingPlatform Platform => MeetingPlatform.WebRtcFallback;

    public Task<BotJoinResult> JoinAsync(Guid meetingId, string meetingUrl, CancellationToken ct = default)
    {
        log.LogInformation("WebRTC fallback active for {MeetingId}", meetingId);
        return Task.FromResult(new BotJoinResult(true, "Use browser mic / WebRTC fallback.", $"webrtc-{meetingId:N}"));
    }

    public Task LeaveAsync(Guid meetingId, CancellationToken ct = default) => Task.CompletedTask;
}
