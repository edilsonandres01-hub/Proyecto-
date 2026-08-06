using Microsoft.AspNetCore.SignalR;

namespace Meeting.Api.Hubs;

public sealed class MeetingHub : Hub
{
    public Task JoinMeeting(string meetingId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, GroupName(meetingId));

    public Task LeaveMeeting(string meetingId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(meetingId));

    public static string GroupName(string meetingId) => $"meeting:{meetingId}";
}
