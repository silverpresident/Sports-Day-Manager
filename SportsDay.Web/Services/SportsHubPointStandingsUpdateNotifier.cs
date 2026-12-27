using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Hubs;

namespace SportsDay.Web.Services;

/// <summary>
/// Broadcasts completed point-standings updates to connected clients.
/// </summary>
public sealed class SportsHubPointStandingsUpdateNotifier : IPointStandingsUpdateNotifier
{
    private readonly IHubContext<SportsHub> _hubContext;
    private readonly ILogger<SportsHubPointStandingsUpdateNotifier> _logger;

    /// <summary>Initializes the notifier.</summary>
    public SportsHubPointStandingsUpdateNotifier(
        IHubContext<SportsHub> hubContext,
        ILogger<SportsHubPointStandingsUpdateNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task NotifyUpdatedAsync()
    {
        try
        {
            await _hubContext.Clients.All.SendAsync("ReceiveLeaderboardUpdate");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error broadcasting point standings update");
            throw;
        }
    }
}
