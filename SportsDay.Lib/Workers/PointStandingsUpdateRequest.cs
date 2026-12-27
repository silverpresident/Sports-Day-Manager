namespace SportsDay.Lib.Workers;

/// <summary>
/// Describes one point-standings update to be processed in the background.
/// </summary>
public sealed record PointStandingsUpdateRequest(
    PointStandingsUpdateType Type,
    Guid? TournamentId,
    int? HouseId,
    Guid? ParticipantId,
    Guid? EventId,
    string UpdatedBy);

/// <summary>
/// The supported point-standings update targets.
/// </summary>
public enum PointStandingsUpdateType
{
    Tournament,
    House,
    Participant,
    Event
}
