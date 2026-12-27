using System.Collections.Concurrent;
using System.Threading.Channels;

namespace SportsDay.Lib.Workers;

/// <summary>
/// In-memory queue for point-standings updates.
/// Tournament and house updates are coalesced for five minutes.
/// </summary>
public sealed class PointStandingsUpdateQueue : IPointStandingsUpdateQueue
{
    private static readonly TimeSpan ThrottleDuration = TimeSpan.FromMinutes(5);
    private readonly Channel<PointStandingsUpdateRequest> _queue = Channel.CreateUnbounded<PointStandingsUpdateRequest>();
    private readonly ConcurrentDictionary<string, DateTime> _throttleExpirations = new();
    private readonly object _throttleLock = new();

    /// <inheritdoc />
    public ValueTask<PointStandingsUpdateQueueResult> QueueAsync(
        PointStandingsUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var throttleKey = GetThrottleKey(request);
        if (throttleKey != null)
        {
            var now = DateTime.Now;
            lock (_throttleLock)
            {
                if (_throttleExpirations.TryGetValue(throttleKey, out var availableAt) && availableAt > now)
                {
                    return ValueTask.FromResult(new PointStandingsUpdateQueueResult(false, availableAt));
                }

                _throttleExpirations[throttleKey] = now.Add(ThrottleDuration);
            }
        }

        return QueueAndReturnResultAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<PointStandingsUpdateRequest> DequeueAllAsync(CancellationToken cancellationToken)
    {
        return _queue.Reader.ReadAllAsync(cancellationToken);
    }

    private async ValueTask<PointStandingsUpdateQueueResult> QueueAndReturnResultAsync(
        PointStandingsUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _queue.Writer.WriteAsync(request, cancellationToken);
        return new PointStandingsUpdateQueueResult(true, null);
    }

    private static string? GetThrottleKey(PointStandingsUpdateRequest request)
    {
        return request.Type switch
        {
            PointStandingsUpdateType.Tournament when request.TournamentId.HasValue => $"tournament:{request.TournamentId}",
            PointStandingsUpdateType.House when request.TournamentId.HasValue && request.HouseId.HasValue =>
                $"house:{request.TournamentId}:{request.HouseId}",
            _ => null
        };
    }
}
