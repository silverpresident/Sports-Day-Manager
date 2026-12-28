using SportsDay.Lib.Models;

namespace SportsDay.Lib.Services.Interfaces;

public interface IParticipantService
{
    Task<Participant?> GetByIdAsync(Guid id);
    Task<IEnumerable<Participant>> GetAllAsync();
    Task<IEnumerable<Participant>> GetByTournamentIdAsync(Guid tournamentId);
    Task<IEnumerable<Participant>> GetByHouseIdAsync(int houseId);
    Task<IEnumerable<Participant>> GetByTournamentAndHouseAsync(Guid tournamentId, int houseId);
    Task<Participant> CreateAsync(Participant participant);
    Task UpdateAsync(Participant participant);
    /// <summary>Moves a participant to a house and updates any unscored registrations.</summary>
    Task MoveToHouseAsync(Guid participantId, int houseId, string updatedBy);
    /// <summary>
    /// Recalculates the age and class group for every participant in a tournament.
    /// </summary>
    /// <param name="tournamentId">The tournament whose participants should be recalculated.</param>
    /// <param name="updatedBy">The user or process initiating the recalculation.</param>
    Task RecalculateAgeClassificationsForTournamentAsync(Guid tournamentId, string updatedBy);
    Task DeleteAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
}
