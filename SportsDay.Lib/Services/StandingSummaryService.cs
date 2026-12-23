using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>
/// Rebuilds persisted leaderboard summaries from recorded results.
/// </summary>
public class StandingSummaryService : IStandingSummaryService
{
    private readonly SportsDayDbContext _context;
    private readonly ILogger<StandingSummaryService> _logger;

    /// <summary>Initializes the service.</summary>
    public StandingSummaryService(SportsDayDbContext context, ILogger<StandingSummaryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<TournamentHouseSummary>> RefreshAsync(
        Guid tournamentId,
        DivisionType? division,
        int? houseId,
        string updatedBy)
    {
        try
        {
            var divisions = division.HasValue
                ? new[] { division.Value }
                : new[] { DivisionType.Boys, DivisionType.Girls, DivisionType.Open };
            var summaries = new List<TournamentHouseSummary>();

            foreach (var summaryDivision in divisions)
            {
                var existingQuery = _context.TournamentHouseSummaries
                    .Where(summary => summary.TournamentId == tournamentId
                        && summary.Division == summaryDivision
                        && summary.ClassGroupNumber == 0);
                if (houseId.HasValue)
                {
                    existingQuery = existingQuery.Where(summary => summary.HouseId == houseId.Value);
                }

                _context.TournamentHouseSummaries.RemoveRange(await existingQuery.ToListAsync());

                var resultsQuery = _context.Results
                    .Include(result => result.Event)
                    .Where(result => result.TournamentId == tournamentId && result.Placement.HasValue);
                if (summaryDivision != DivisionType.Open)
                {
                    resultsQuery = resultsQuery.Where(result => result.Event.GenderGroup == summaryDivision);
                }
                if (houseId.HasValue)
                {
                    resultsQuery = resultsQuery.Where(result => result.HouseId == houseId.Value);
                }

                var groupedPoints = await resultsQuery
                    .GroupBy(result => result.HouseId)
                    .Select(group => new { HouseId = group.Key, Points = group.Sum(result => result.Points) })
                    .ToListAsync();

                summaries.AddRange(groupedPoints.Select(points => new TournamentHouseSummary
                {
                    Id = Guid.NewGuid(),
                    TournamentId = tournamentId,
                    HouseId = points.HouseId,
                    Division = summaryDivision,
                    ClassGroupNumber = 0,
                    Points = points.Points,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = updatedBy,
                    UpdatedBy = updatedBy
                }));
            }

            await _context.TournamentHouseSummaries.AddRangeAsync(summaries);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Refreshed {Count} standing summaries for tournament {TournamentId}", summaries.Count, tournamentId);
            return summaries;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing standing summaries for tournament {TournamentId}", tournamentId);
            throw;
        }
    }
}
