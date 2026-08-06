using Meeting.Api.Hubs;
using Meeting.Application.Abstractions;
using Meeting.Contracts.Events;
using Microsoft.AspNetCore.SignalR;

namespace Meeting.Api.Services;

public sealed class SignalRMeetingNotifier(IHubContext<MeetingHub> hub) : IMeetingNotifier
{
    public Task TranscriptAsync(Guid meetingId, TranscriptEvent ev, CancellationToken ct = default) =>
        hub.Clients.Group(MeetingHub.GroupName(meetingId.ToString()))
            .SendAsync("transcript", ev, ct);

    public Task InsightAsync(Guid meetingId, InsightDetectedEvent ev, CancellationToken ct = default) =>
        hub.Clients.Group(MeetingHub.GroupName(meetingId.ToString()))
            .SendAsync("insight", ev, ct);

    public Task CopilotAsync(Guid meetingId, CopilotSuggestionReadyEvent ev, CancellationToken ct = default) =>
        hub.Clients.Group(MeetingHub.GroupName(meetingId.ToString()))
            .SendAsync("copilot", ev, ct);

    public Task NotesAsync(Guid meetingId, NotesSnapshotUpdatedEvent ev, CancellationToken ct = default) =>
        hub.Clients.Group(MeetingHub.GroupName(meetingId.ToString()))
            .SendAsync("notes", ev, ct);
}
