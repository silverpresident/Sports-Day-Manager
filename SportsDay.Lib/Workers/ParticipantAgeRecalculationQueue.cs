using System.Threading.Channels;

namespace SportsDay.Lib.Workers;

/// <summary>
/// In-memory queue for participant age recalculation jobs.
/// </summary>
public sealed class ParticipantAgeRecalculationQueue : IParticipantAgeRecalculationQueue
{
    private readonly Channel<ParticipantAgeRecalculationRequest> _queue =
        Channel.CreateUnbounded<ParticipantAgeRecalculationRequest>();

    /// <inheritdoc />
    public ValueTask QueueAsync(Guid tournamentId, string updatedBy, CancellationToken cancellationToken = default)
    {
        return _queue.Writer.WriteAsync(
            new ParticipantAgeRecalculationRequest(tournamentId, updatedBy),
            cancellationToken);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<ParticipantAgeRecalculationRequest> DequeueAllAsync(CancellationToken cancellationToken)
    {
        return _queue.Reader.ReadAllAsync(cancellationToken);
    }
}
