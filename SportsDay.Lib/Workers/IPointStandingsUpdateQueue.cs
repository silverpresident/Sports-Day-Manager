namespace SportsDay.Lib.Workers;

/// <summary>
/// Queues point-standings updates for background processing.
/// </summary>
public interface IPointStandingsUpdateQueue
{
    /// <summary>
    /// Queues an update when it is not currently throttled.
    /// </summary>
    ValueTask<PointStandingsUpdateQueueResult> QueueAsync(
        PointStandingsUpdateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads queued updates until cancellation is requested.
    /// </summary>
    IAsyncEnumerable<PointStandingsUpdateRequest> DequeueAllAsync(CancellationToken cancellationToken);
}

/// <summary>
/// The outcome of attempting to queue a point-standings update.
/// </summary>
public sealed record PointStandingsUpdateQueueResult(bool IsQueued, DateTime? AvailableAt);
