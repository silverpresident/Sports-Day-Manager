using SportsDay.Lib.Models;
using SportsDay.Lib.Enums;

namespace SportsDay.Lib.Services.Interfaces;

public interface IEventService
{
    Task<Event?> GetByIdAsync(Guid id);
    Task<IEnumerable<Event>> GetAllAsync();
    Task<IEnumerable<Event>> GetByTournamentIdAsync(Guid tournamentId);
    Task<IEnumerable<Event>> GetByActiveTournamentAsync();
    Task<Event?> GetByIdWithResultsAsync(Guid id);
    Task<Event?> GetByIdWithDetailsAsync(Guid id);
    Task<Event> CreateAsync(Event evt);
    Task UpdateAsync(Event evt);
    Task DeleteAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
    Task<int> GetNextEventNumberAsync(Guid tournamentId);
    Task<Event?> GetNextEventAsync(Guid currentEventId);
    Task<Event?> GetPreviousEventAsync(Guid currentEventId);
    Task<IEnumerable<Participant>> GetEligibleParticipantsAsync(Guid eventId);
    Task<Result> AddParticipantToEventAsync(Guid eventId, Guid participantId, string createdBy);
    Task RemoveParticipantFromEventAsync(Guid eventId, Guid participantId);
    /// <summary>Gets registrations (including unscored result rows) for an event.</summary>
    Task<IEnumerable<Result>> GetRegistrationsByEventAsync(Guid eventId);
    /// <summary>Gets registrations for a participant.</summary>
    Task<IEnumerable<Result>> GetRegistrationsByParticipantAsync(Guid participantId);
    /// <summary>Deletes the supplied events after validating that they belong to the tournament.</summary>
    Task DeleteFromTournamentAsync(Guid tournamentId, IEnumerable<Guid> eventIds);
}
