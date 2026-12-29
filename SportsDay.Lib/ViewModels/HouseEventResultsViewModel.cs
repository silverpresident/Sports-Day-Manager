using SportsDay.Lib.Models;

namespace SportsDay.Lib.ViewModels;

/// <summary>
/// Contains the active-tournament event results for a house.
/// </summary>
public class HouseEventResultsViewModel
{
    /// <summary>
    /// Gets or sets the selected house.
    /// </summary>
    public House House { get; set; } = null!;

    /// <summary>
    /// Gets or sets the active tournament, when one is configured.
    /// </summary>
    public Tournament? ActiveTournament { get; set; }

    /// <summary>
    /// Gets or sets the house's event results in the active tournament.
    /// </summary>
    public IEnumerable<ResultViewModel> Results { get; set; } = Enumerable.Empty<ResultViewModel>();

    /// <summary>
    /// Gets the total points earned by the house in the listed results.
    /// </summary>
    public int TotalPoints => Results.Sum(result => result.Points);
}
