namespace SportsDay.Lib.Workers;

/// <summary>
/// Queues participant age and class-group recalculations for background processing.
/// </summary>
public interface IParticipantAgeRecalculationQueue
{
    /// <summary>
    /// Queues a tournament participant recalculation.
    /// </summary>
    /// <param name="tournamentId">The tournament whose participants require recalculation.</param>
    /// <param name="updatedBy">The user or process that changed the age date.</param>
    /// <param name="cancellationToken">A token that can cancel queueing the work item.</param>
    ValueTask QueueAsync(Guid tournamentId, string updatedBy, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads queued recalculation requests.
    /// </summary>
    /// <param name="cancellationToken">A token that stops background processing.</param>
    IAsyncEnumerable<ParticipantAgeRecalculationRequest> DequeueAllAsync(CancellationToken cancellationToken);
}
