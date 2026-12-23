using SportsDay.Lib.Models;

namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Manages tournament announcements.
/// </summary>
public interface IAnnouncementService
{
    /// <summary>Gets announcements for a tournament.</summary>
    Task<IEnumerable<Announcement>> GetByTournamentIdAsync(Guid tournamentId);

    /// <summary>Gets an announcement by ID.</summary>
    Task<Announcement?> GetByIdAsync(Guid id);

    /// <summary>Creates an announcement.</summary>
    Task<Announcement> CreateAsync(Announcement announcement);

    /// <summary>Updates an announcement.</summary>
    Task UpdateAsync(Announcement announcement);

    /// <summary>Deletes an announcement.</summary>
    Task DeleteAsync(Guid id);
}
