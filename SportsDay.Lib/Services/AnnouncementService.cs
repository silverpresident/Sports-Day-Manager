using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>
/// Provides data access for tournament announcements.
/// </summary>
public class AnnouncementService : IAnnouncementService
{
    private readonly SportsDayDbContext _context;
    private readonly ILogger<AnnouncementService> _logger;

    /// <summary>Initializes the service.</summary>
    public AnnouncementService(SportsDayDbContext context, ILogger<AnnouncementService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<Announcement>> GetByTournamentIdAsync(Guid tournamentId)
    {
        try
        {
            return await _context.Announcements.AsNoTracking()
                .Where(a => a.TournamentId == tournamentId)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving announcements for tournament {TournamentId}", tournamentId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<Announcement>> GetActiveByTournamentIdAsync(Guid tournamentId, DateTime now)
    {
        try
        {
            return await _context.Announcements.AsNoTracking()
                .Where(announcement => announcement.TournamentId == tournamentId
                    && announcement.IsEnabled
                    && (!announcement.ExpiresAt.HasValue || announcement.ExpiresAt > now))
                .OrderByDescending(announcement => announcement.Priority)
                .ThenByDescending(announcement => announcement.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active announcements for tournament {TournamentId}", tournamentId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Announcement?> GetByIdAsync(Guid id)
    {
        try
        {
            return await _context.Announcements.FindAsync(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving announcement {AnnouncementId}", id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Announcement?> GetByIdWithTournamentAsync(Guid id)
    {
        try
        {
            return await _context.Announcements
                .Include(announcement => announcement.Tournament)
                .AsNoTracking()
                .FirstOrDefaultAsync(announcement => announcement.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving announcement {AnnouncementId} with tournament", id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Announcement> CreateAsync(Announcement announcement)
    {
        try
        {
            announcement.Id = Guid.NewGuid();
            announcement.CreatedAt = DateTime.Now;
            _context.Announcements.Add(announcement);
            await _context.SaveChangesAsync();
            return announcement;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating announcement for tournament {TournamentId}", announcement.TournamentId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Announcement announcement)
    {
        try
        {
            announcement.UpdatedAt = DateTime.Now;
            _context.Announcements.Update(announcement);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating announcement {AnnouncementId}", announcement.Id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id)
    {
        try
        {
            var announcement = await _context.Announcements.FindAsync(id)
                ?? throw new KeyNotFoundException("Announcement not found.");
            _context.Announcements.Remove(announcement);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting announcement {AnnouncementId}", id);
            throw;
        }
    }
}
