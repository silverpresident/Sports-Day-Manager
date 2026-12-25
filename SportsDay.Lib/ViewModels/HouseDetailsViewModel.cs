using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;

namespace SportsDay.Lib.ViewModels;

public class HouseDetailsViewModel
{
    public House House { get; set; } = null!;
    public Tournament? ActiveTournament { get; set; }
    public IEnumerable<HouseLeaderViewModel> HouseLeaders { get; set; } = new List<HouseLeaderViewModel>();
    public int TotalPoints { get; set; }
    public int OverallRank { get; set; }
    public int TotalHouses { get; set; }
    public bool HasStandings { get; set; }
    public IEnumerable<HouseEventResultViewModel> EventResults { get; set; } = new List<HouseEventResultViewModel>();
    public IEnumerable<DivisionSummaryViewModel> DivisionSummaries { get; set; } = new List<DivisionSummaryViewModel>();
    public IEnumerable<HouseRankingViewModel> AllHouseRankings { get; set; } = new List<HouseRankingViewModel>();
}

/// <summary>
/// Represents a house leader for public display without exposing an Identity user identifier.
/// </summary>
public class HouseLeaderViewModel
{
    /// <summary>
    /// Gets or sets the leader's display name.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
}

public class HouseEventResultViewModel
{
    public Guid EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public int EventNumber { get; set; }
    public DivisionType Division { get; set; }
    /// <summary>
    /// The class group of the event.
    /// </summary>
    public int ClassGroupNumber { get; set; }
    /// <summary>
    /// The class group of the event.
    /// </summary>
    public string ClassGroupLabel
    {
        get
        {
            return (ClassGroupNumber == 0 ? "Open" : $"Class {ClassGroupNumber}");
        }
    }
    public int? Placement { get; set; }
    public int Points { get; set; }
    public string? ParticipantName { get; set; }
    public bool IsNewRecord { get; set; }
}

public class DivisionSummaryViewModel
{
    public DivisionType Division { get; set; }
    public int TotalPoints { get; set; }
    public int Rank { get; set; }
    public int TotalHouses { get; set; }
}

public class HouseRankingViewModel
{
    public int HouseId { get; set; }
    public string HouseName { get; set; } = string.Empty;
    public string HouseColor { get; set; } = string.Empty;
    public int TotalPoints { get; set; }
    public int Rank { get; set; }
}
