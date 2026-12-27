using SportsDay.Lib.Workers;

namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Validates and queues point-standings updates for the active tournament.
/// </summary>
public interface IPointStandingsTriggerService
{
    /// <summary>Queues a full active-tournament standings update.</summary>
    Task<PointStandingsUpdateQueueResult> QueueActiveTournamentAsync(string updatedBy);

    /// <summary>Queues a house standings update in the active tournament.</summary>
    Task<PointStandingsUpdateQueueResult> QueueActiveTournamentHouseAsync(int houseId, string updatedBy);

    /// <summary>Queues an athlete point-total update.</summary>
    Task<PointStandingsUpdateQueueResult> QueueParticipantAsync(Guid participantId, string updatedBy);

    /// <summary>Queues an event point-allocation update.</summary>
    Task<PointStandingsUpdateQueueResult> QueueEventAsync(Guid eventId, string updatedBy);
}
