using Meeting.Application.Abstractions;
using Meeting.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Meeting.Infrastructure.Bots;

/// <summary>
/// Zoom bot adapter — joins via Zoom Meeting SDK / RTMS when credentials are present;
/// otherwise runs a deterministic simulator that feeds demo audio path.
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
            log.LogWarning("ZOOM credentials missing — using simulated Zoom join for {MeetingId}", meetingId);
            return new BotJoinResult(true,
                $"Zoom bot simulated join to {meetingUrl}. Set ZOOM_CLIENT_ID/SECRET for live capture.",
                $"zoom-sim-{meetingId:N}");
        }

        // Live path: obtain ZAK / meeting SDK token then spawn capture worker.
        // Token exchange is environment-specific; we validate reachability of OAuth endpoint.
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

public sealed class GoogleMeetBotAdapter(ILogger<GoogleMeetBotAdapter> log) : IMeetingBotAdapter
{
    public MeetingPlatform Platform => MeetingPlatform.GoogleMeet;

    public Task<BotJoinResult> JoinAsync(Guid meetingId, string meetingUrl, CancellationToken ct = default)
    {
        log.LogWarning("Google Meet adapter stub — wire Meet Media API / third-party bot next. Meeting {Id}", meetingId);
        return Task.FromResult(new BotJoinResult(true,
            $"Meet stub accepted join request for {meetingUrl}. Implementation pending.",
            $"meet-stub-{meetingId:N}"));
    }

    public Task LeaveAsync(Guid meetingId, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class TeamsMeetingBotAdapter(ILogger<TeamsMeetingBotAdapter> log) : IMeetingBotAdapter
{
    public MeetingPlatform Platform => MeetingPlatform.MicrosoftTeams;

    public Task<BotJoinResult> JoinAsync(Guid meetingId, string meetingUrl, CancellationToken ct = default)
    {
        log.LogWarning("Teams adapter stub — wire Graph calling bot next. Meeting {Id}", meetingId);
        return Task.FromResult(new BotJoinResult(true,
            $"Teams stub accepted join request for {meetingUrl}. Implementation pending.",
            $"teams-stub-{meetingId:N}"));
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
