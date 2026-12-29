using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>
/// Provides data access for event updates.
/// </summary>
public class EventUpdateService : IEventUpdateService
{
    private readonly SportsDayDbContext _context;
    private readonly ILogger<EventUpdateService> _logger;

    /// <summary>Initializes the service.</summary>
    public EventUpdateService(SportsDayDbContext context, ILogger<EventUpdateService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<EventUpdate>> GetByTournamentIdAsync(Guid tournamentId)
    {
        try
        {
            return await _context.EventUpdates.AsNoTracking()
                .Include(update => update.Event)
                .Include(update => update.Tournament)
                .Where(update => update.TournamentId == tournamentId)
                .OrderByDescending(update => update.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving event updates for tournament {TournamentId}", tournamentId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<EventUpdate?> GetByIdAsync(Guid id)
    {
        try
        {
            return await _context.EventUpdates.FindAsync(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving event update {EventUpdateId}", id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<EventUpdate> CreateAsync(EventUpdate eventUpdate)
    {
        try
        {
            eventUpdate.Id = Guid.NewGuid();
            eventUpdate.CreatedAt = DateTime.Now;
            _context.EventUpdates.Add(eventUpdate);
            await _context.SaveChangesAsync();
            return eventUpdate;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating event update for event {EventId}", eventUpdate.EventId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(EventUpdate eventUpdate)
    {
        try
        {
            eventUpdate.UpdatedAt = DateTime.Now;
            _context.EventUpdates.Update(eventUpdate);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating event update {EventUpdateId}", eventUpdate.Id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id)
    {
        try
        {
            var eventUpdate = await _context.EventUpdates.FindAsync(id)
                ?? throw new KeyNotFoundException("Event update not found.");
            _context.EventUpdates.Remove(eventUpdate);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting event update {EventUpdateId}", id);
            throw;
        }
    }
}
