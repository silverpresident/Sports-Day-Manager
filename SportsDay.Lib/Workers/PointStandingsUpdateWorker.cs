using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Workers;

/// <summary>
/// Processes queued point-standings updates outside HTTP and MCP request paths.
/// </summary>
public sealed class PointStandingsUpdateWorker : BackgroundService
{
    private readonly IPointStandingsUpdateQueue _queue;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<PointStandingsUpdateWorker> _logger;

    /// <summary>Initializes the worker.</summary>
    public PointStandingsUpdateWorker(
        IPointStandingsUpdateQueue queue,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<PointStandingsUpdateWorker> logger)
    {
        _queue = queue;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var request in _queue.DequeueAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                var standingsService = scope.ServiceProvider.GetRequiredService<IPointStandingsService>();
                var dashboardService = scope.ServiceProvider.GetRequiredService<IDashboardService>();
                var notifier = scope.ServiceProvider.GetRequiredService<IPointStandingsUpdateNotifier>();

                switch (request.Type)
                {
                    case PointStandingsUpdateType.Tournament:
                        await standingsService.RefreshTournamentAsync(request.TournamentId!.Value, request.UpdatedBy);
                        break;
                    case PointStandingsUpdateType.House:
                        await standingsService.RefreshHouseAsync(request.TournamentId!.Value, request.HouseId!.Value, request.UpdatedBy);
                        break;
                    case PointStandingsUpdateType.Participant:
                        await standingsService.RefreshParticipantAsync(request.ParticipantId!.Value, request.UpdatedBy);
                        break;
                    case PointStandingsUpdateType.Event:
                        await standingsService.RefreshEventAsync(request.EventId!.Value, request.UpdatedBy);
                        break;
                    default:
                        throw new InvalidOperationException($"Unsupported standings update type: {request.Type}.");
                }

                dashboardService.InvalidateCache();
                await notifier.NotifyUpdatedAsync();
                _logger.LogInformation("Completed queued {UpdateType} point standings update", request.Type);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing queued {UpdateType} point standings update", request.Type);
            }
        }
    }
}
