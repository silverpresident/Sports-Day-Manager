namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Recalculates point totals used by standings and individual athletes.
/// </summary>
public interface IPointStandingsService
{
    /// <summary>Rebuilds all persisted house standings for a tournament.</summary>
    Task RefreshTournamentAsync(Guid tournamentId, string updatedBy);

    /// <summary>Rebuilds persisted house standings for one house in a tournament.</summary>
    Task RefreshHouseAsync(Guid tournamentId, int houseId, string updatedBy);

    /// <summary>Recalculates an athlete's total points from their results.</summary>
    Task RefreshParticipantAsync(Guid participantId, string updatedBy);

    /// <summary>Recalculates point allocations for every result in an event.</summary>
    Task RefreshEventAsync(Guid eventId, string updatedBy);
}
