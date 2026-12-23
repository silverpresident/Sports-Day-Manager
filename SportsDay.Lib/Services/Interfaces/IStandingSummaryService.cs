using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;

namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Rebuilds house standings summaries from recorded result points.
/// </summary>
public interface IStandingSummaryService
{
    /// <summary>
    /// Rebuilds overall or division standings for a tournament, optionally limited to one house.
    /// </summary>
    Task<IEnumerable<TournamentHouseSummary>> RefreshAsync(
        Guid tournamentId,
        DivisionType? division,
        int? houseId,
        string updatedBy);
}
