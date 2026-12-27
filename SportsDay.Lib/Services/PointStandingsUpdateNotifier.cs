using Microsoft.Extensions.Logging;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>
/// Default no-op notification implementation for hosts without real-time clients.
/// </summary>
public sealed class PointStandingsUpdateNotifier : IPointStandingsUpdateNotifier
{
    private readonly ILogger<PointStandingsUpdateNotifier> _logger;

    /// <summary>Initializes the default notifier.</summary>
    public PointStandingsUpdateNotifier(ILogger<PointStandingsUpdateNotifier> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task NotifyUpdatedAsync()
    {
        _logger.LogDebug("No real-time point standings notifier is configured by this host.");
        return Task.CompletedTask;
    }
}
