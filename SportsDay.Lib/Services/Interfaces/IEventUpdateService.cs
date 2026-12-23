using SportsDay.Lib.Models;

namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Manages updates published for tournament events.
/// </summary>
public interface IEventUpdateService
{
    /// <summary>Gets event updates for a tournament.</summary>
    Task<IEnumerable<EventUpdate>> GetByTournamentIdAsync(Guid tournamentId);

    /// <summary>Gets an event update by ID.</summary>
    Task<EventUpdate?> GetByIdAsync(Guid id);

    /// <summary>Creates an event update.</summary>
    Task<EventUpdate> CreateAsync(EventUpdate eventUpdate);

    /// <summary>Updates an event update.</summary>
    Task UpdateAsync(EventUpdate eventUpdate);

    /// <summary>Deletes an event update.</summary>
    Task DeleteAsync(Guid id);
}
