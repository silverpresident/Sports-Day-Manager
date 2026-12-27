using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Workers;

/// <summary>
/// Recalculates participant ages and class groups after a tournament age-date change.
/// </summary>
public sealed class ParticipantAgeRecalculationWorker : BackgroundService
{
    private readonly IParticipantAgeRecalculationQueue _queue;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<ParticipantAgeRecalculationWorker> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ParticipantAgeRecalculationWorker"/> class.
    /// </summary>
    public ParticipantAgeRecalculationWorker(
        IParticipantAgeRecalculationQueue queue,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<ParticipantAgeRecalculationWorker> logger)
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
                var participantService = scope.ServiceProvider.GetRequiredService<IParticipantService>();

                await participantService.RecalculateAgeClassificationsForTournamentAsync(
                    request.TournamentId,
                    request.UpdatedBy);

                _logger.LogInformation(
                    "Completed participant age recalculation for tournament {TournamentId}",
                    request.TournamentId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error recalculating participant ages for tournament {TournamentId}",
                    request.TournamentId);
            }
        }
    }
}
