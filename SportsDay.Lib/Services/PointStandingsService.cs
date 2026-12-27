using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>
/// Recalculates persisted standings, athlete totals, and event point allocations.
/// </summary>
public sealed class PointStandingsService : IPointStandingsService
{
    private readonly SportsDayDbContext _context;
    private readonly IStandingSummaryService _standingSummaryService;
    private readonly ILogger<PointStandingsService> _logger;

    /// <summary>Initializes the service.</summary>
    public PointStandingsService(
        SportsDayDbContext context,
        IStandingSummaryService standingSummaryService,
        ILogger<PointStandingsService> logger)
    {
        _context = context;
        _standingSummaryService = standingSummaryService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task RefreshTournamentAsync(Guid tournamentId, string updatedBy)
    {
        await _standingSummaryService.RefreshAsync(tournamentId, null, null, updatedBy);
    }

    /// <inheritdoc />
    public async Task RefreshHouseAsync(Guid tournamentId, int houseId, string updatedBy)
    {
        await _standingSummaryService.RefreshAsync(tournamentId, null, houseId, updatedBy);
    }

    /// <inheritdoc />
    public async Task RefreshParticipantAsync(Guid participantId, string updatedBy)
    {
        try
        {
            var participant = await _context.Participants
                .Include(candidate => candidate.Results)
                .FirstOrDefaultAsync(candidate => candidate.Id == participantId)
                ?? throw new KeyNotFoundException("Participant not found.");

            participant.Points = participant.Results.Sum(result => result.Points);
            participant.UpdatedAt = DateTime.Now;
            participant.UpdatedBy = updatedBy;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Refreshed points for participant {ParticipantId}", participantId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing points for participant {ParticipantId}", participantId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task RefreshEventAsync(Guid eventId, string updatedBy)
    {
        try
        {
            var evt = await _context.Events
                .Include(candidate => candidate.Results)
                .FirstOrDefaultAsync(candidate => candidate.Id == eventId)
                ?? throw new KeyNotFoundException("Event not found.");

            foreach (var result in evt.Results)
            {
                result.Points = result.IsDisqualified || result.ResultLabel != null || !result.Placement.HasValue
                    ? 0
                    : CalculatePoints(evt.PointSystem, result.Placement.Value);
                result.UpdatedAt = DateTime.Now;
                result.UpdatedBy = updatedBy;
            }

            var participantIds = evt.Results.Select(result => result.ParticipantId).Distinct().ToList();
            var participants = await _context.Participants
                .Where(participant => participantIds.Contains(participant.Id))
                .ToListAsync();
            foreach (var participant in participants)
            {
                var results = await _context.Results
                    .Where(result => result.ParticipantId == participant.Id)
                    .ToListAsync();
                participant.Points = results.Sum(result => result.Points);
                participant.UpdatedAt = DateTime.Now;
                participant.UpdatedBy = updatedBy;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Refreshed points for event {EventId}", eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing points for event {EventId}", eventId);
            throw;
        }
    }

    private static int CalculatePoints(string pointSystem, int placement)
    {
        var points = pointSystem.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var parsedPoints) ? parsedPoints : 0)
            .ToArray();
        return placement > 0 && placement <= points.Length ? points[placement - 1] : 0;
    }
}
