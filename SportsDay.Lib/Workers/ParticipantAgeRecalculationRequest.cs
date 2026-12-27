namespace SportsDay.Lib.Workers;

/// <summary>
/// Describes a queued participant age and class-group recalculation.
/// </summary>
/// <param name="TournamentId">The tournament whose participants require recalculation.</param>
/// <param name="UpdatedBy">The user or process that changed the age date.</param>
public sealed record ParticipantAgeRecalculationRequest(Guid TournamentId, string UpdatedBy);
