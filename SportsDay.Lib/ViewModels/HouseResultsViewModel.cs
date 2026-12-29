using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;

namespace SportsDay.Lib.ViewModels;

public class HouseResultsViewModel
{
    public House House { get; set; } = null!;
    public Tournament? ActiveTournament { get; set; }
    public IEnumerable<HouseParticipantResultViewModel> Participants { get; set; } = new List<HouseParticipantResultViewModel>();
    public int TotalParticipants { get; set; }
    public int TotalPoints { get; set; }
}

public class HouseParticipantResultViewModel
{
    public Guid ParticipantId { get; set; }
    public int ParticipantNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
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
    public string AgeGroup { get; set; } = string.Empty;
    public int TotalPoints { get; set; }
    public int EventCount { get; set; }
    public IEnumerable<ParticipantEventResultViewModel> EventResults { get; set; } = new List<ParticipantEventResultViewModel>();
}

public class ParticipantEventResultViewModel
{
    public Guid EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string ClassGroupLabel { get; set; } = string.Empty;
    
    public int EventNumber { get; set; }
    public int? Placement { get; set; }
    public int Points { get; set; }
    public bool IsNewRecord { get; set; }
    public decimal? SpeedOrDistance { get; set; }
}
