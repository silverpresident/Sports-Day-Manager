using Microsoft.AspNetCore.SignalR;

namespace SportsDay.Web.Hubs;

public class SportsHub : Hub
{
}

/// <summary>
/// Privileged hub for staff-initiated broadcast commands. Public clients subscribe only to <see cref="SportsHub"/>.
/// </summary>
[Microsoft.AspNetCore.Authorization.Authorize(Policy = "McpAccess")]
public class AdminSportsHub : Hub
{
    public async Task SendEventUpdate(string eventName, string status)
    {
        await Clients.All.SendAsync("ReceiveEventUpdate", eventName, status);
    }

    public async Task SendResult(string eventName, string participantName, string result)
    {
        await Clients.All.SendAsync("ReceiveResult", eventName, participantName, result);
    }

    public async Task SendLeaderboardUpdate()
    {
        await Clients.All.SendAsync("ReceiveLeaderboardUpdate");
    }

    public async Task SendAnnouncement()
    {
        await Clients.All.SendAsync("ReceiveAnnouncement");
    }

    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}
