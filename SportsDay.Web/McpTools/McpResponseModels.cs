using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.ViewModels;

namespace SportsDay.Web.McpTools;

/// <summary>Flat response models used by MCP tools to prevent EF navigation graphs crossing the protocol boundary.</summary>
public sealed class McpParticipantResponse
{
    /// <summary>Participant identifier.</summary>
    public Guid Id { get; init; }
    /// <summary>Participant first name.</summary>
    public string FirstName { get; init; } = string.Empty;
    /// <summary>Participant last name.</summary>
    public string LastName { get; init; } = string.Empty;
    /// <summary>Participant's house identifier.</summary>
    public int HouseId { get; init; }
    /// <summary>Participant's house name, when loaded.</summary>
    public string? HouseName { get; init; }
    /// <summary>Participant's tournament identifier.</summary>
    public Guid TournamentId { get; init; }
    /// <summary>System-assigned number within the tournament.</summary>
    public int ParticipantNumber { get; init; }
    /// <summary>Participant's division.</summary>
    public DivisionType GenderGroup { get; init; }
    /// <summary>Participant date of birth.</summary>
    public DateTime DateOfBirth { get; init; }
    /// <summary>Participant age at the tournament age date.</summary>
    public int AgeInYears { get; init; }
    /// <summary>Participant class group number.</summary>
    public int ClassGroupNumber { get; init; }
    /// <summary>Participant class group label.</summary>
    public string ClassGroupLabel { get; init; } = string.Empty;
    /// <summary>Participant notes.</summary>
    public string? Notes { get; init; }
}

/// <summary>Flat response model for a result.</summary>
public sealed class McpResultResponse
{
    /// <summary>Result identifier.</summary>
    public Guid Id { get; init; }
    /// <summary>Event identifier.</summary>
    public Guid EventId { get; init; }
    /// <summary>Event name, when loaded.</summary>
    public string? EventName { get; init; }
    /// <summary>Participant identifier.</summary>
    public Guid ParticipantId { get; init; }
    /// <summary>Participant name, when loaded.</summary>
    public string? ParticipantName { get; init; }
    /// <summary>House identifier.</summary>
    public int HouseId { get; init; }
    /// <summary>Placement.</summary>
    public int? Placement { get; init; }
    /// <summary>Speed or distance measurement.</summary>
    public decimal? SpeedOrDistance { get; init; }
    /// <summary>Points awarded.</summary>
    public int Points { get; init; }
    /// <summary>Whether the result is published.</summary>
    public bool IsPublished { get; init; }
    /// <summary>Optional result label.</summary>
    public string? ResultLabel { get; init; }
}

/// <summary>Flat response model for an event update.</summary>
public sealed class McpEventUpdateResponse
{
    /// <summary>Update identifier.</summary>
    public Guid Id { get; init; }
    /// <summary>Event identifier.</summary>
    public Guid EventId { get; init; }
    /// <summary>Event name, when loaded.</summary>
    public string? EventName { get; init; }
    /// <summary>Tournament identifier.</summary>
    public Guid TournamentId { get; init; }
    /// <summary>Update message.</summary>
    public string Message { get; init; } = string.Empty;
    /// <summary>Creation time.</summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>Flat response model for an event and its detail collections.</summary>
public sealed class McpEventResponse
{
    /// <summary>Event identifier.</summary>
    public Guid Id { get; init; }
    /// <summary>Tournament identifier.</summary>
    public Guid TournamentId { get; init; }
    /// <summary>Event number.</summary>
    public int EventNumber { get; init; }
    /// <summary>Event name.</summary>
    public string Name { get; init; } = string.Empty;
    /// <summary>Division.</summary>
    public DivisionType GenderGroup { get; init; }
    /// <summary>Class group number.</summary>
    public int ClassGroupNumber { get; init; }
    /// <summary>Category.</summary>
    public string Category { get; init; } = string.Empty;
    /// <summary>Event type.</summary>
    public EventType Type { get; init; }
    /// <summary>Scheduled time.</summary>
    public DateTime? ScheduledTime { get; init; }
    /// <summary>Event status.</summary>
    public EventStatus Status { get; init; }
    /// <summary>Whether the event is published.</summary>
    public bool IsPublished { get; init; }
    /// <summary>Point allocation system.</summary>
    public string PointSystem { get; init; } = string.Empty;
    /// <summary>Maximum participant age.</summary>
    public int ParticipantMaxAge { get; init; }
    /// <summary>Maximum participants.</summary>
    public int ParticipantLimit { get; init; }
    /// <summary>Maximum participants from one house.</summary>
    public int MaxParticipantsPerHouse { get; init; }
    /// <summary>Historical event record.</summary>
    public decimal? Record { get; init; }
    /// <summary>Holder of the historical record.</summary>
    public string? RecordHolder { get; init; }
    /// <summary>Results for this event.</summary>
    public IReadOnlyList<McpResultResponse> Results { get; init; } = Array.Empty<McpResultResponse>();
    /// <summary>Updates for this event.</summary>
    public IReadOnlyList<McpEventUpdateResponse> Updates { get; init; } = Array.Empty<McpEventUpdateResponse>();
}

/// <summary>Flat response model for a house-leader assignment.</summary>
public sealed class McpHouseLeaderResponse
{
    /// <summary>Assignment identifier.</summary>
    public Guid Id { get; init; }
    /// <summary>House identifier.</summary>
    public int HouseId { get; init; }
    /// <summary>House name, when loaded.</summary>
    public string? HouseName { get; init; }
    /// <summary>Identity user identifier.</summary>
    public string UserId { get; init; } = string.Empty;
}

/// <summary>Flat response model for dashboard summaries.</summary>
public sealed class McpDashboardResponse
{
    /// <summary>Active tournament name.</summary>
    public string? ActiveTournamentName { get; init; }
    /// <summary>Active tournament identifier.</summary>
    public Guid? ActiveTournamentId { get; init; }
    /// <summary>Total events.</summary>
    public int TotalEvents { get; init; }
    /// <summary>Total participants.</summary>
    public int TotalParticipants { get; init; }
    /// <summary>Total results.</summary>
    public int TotalResults { get; init; }
    /// <summary>Completed events.</summary>
    public int CompletedEvents { get; init; }
    /// <summary>New records.</summary>
    public int NewRecords { get; init; }
    /// <summary>Recent updates.</summary>
    public IReadOnlyList<McpEventUpdateResponse> RecentUpdates { get; init; } = Array.Empty<McpEventUpdateResponse>();
    /// <summary>Recent results.</summary>
    public IReadOnlyList<McpResultResponse> RecentResults { get; init; } = Array.Empty<McpResultResponse>();
}

/// <summary>Flat response model for a persisted standings row.</summary>
public sealed class McpStandingSummaryResponse
{
    /// <summary>Summary identifier.</summary>
    public Guid Id { get; init; }
    /// <summary>Tournament identifier.</summary>
    public Guid TournamentId { get; init; }
    /// <summary>House identifier.</summary>
    public int HouseId { get; init; }
    /// <summary>Division.</summary>
    public DivisionType Division { get; init; }
    /// <summary>Class group number.</summary>
    public int ClassGroupNumber { get; init; }
    /// <summary>Points.</summary>
    public int Points { get; init; }
}

/// <summary>Flat response model for a tournament.</summary>
public sealed class McpTournamentResponse
{
    /// <summary>Tournament identifier.</summary>
    public Guid Id { get; init; }
    /// <summary>Tournament name.</summary>
    public string Name { get; init; } = string.Empty;
    /// <summary>Date on which the tournament takes place.</summary>
    public DateTime TournamentDate { get; init; }
    /// <summary>Date used for participant age calculations.</summary>
    public DateTime AgeDate { get; init; }
    /// <summary>Whether the tournament is active.</summary>
    public bool IsActive { get; init; }
}

/// <summary>Maps domain entities to non-cyclic MCP response models.</summary>
public static class McpResponseMapper
{
    /// <summary>Maps a participant.</summary>
    public static McpParticipantResponse ToMcpResponse(this Participant participant) => new()
    {
        Id = participant.Id, FirstName = participant.FirstName, LastName = participant.LastName,
        HouseId = participant.HouseId, HouseName = participant.House?.Name, TournamentId = participant.TournamentId,
        ParticipantNumber = participant.ParticipantNumber,
        GenderGroup = participant.GenderGroup, DateOfBirth = participant.DateOfBirth, AgeInYears = participant.AgeInYears,
        ClassGroupNumber = participant.ClassGroupNumber, ClassGroupLabel = participant.ClassGroupLabel, Notes = participant.Notes
    };

    /// <summary>Maps a result.</summary>
    public static McpResultResponse ToMcpResponse(this Result result) => new()
    {
        Id = result.Id, EventId = result.EventId, EventName = result.Event?.Name,
        ParticipantId = result.ParticipantId, ParticipantName = result.Participant?.FullName,
        HouseId = result.HouseId, Placement = result.Placement, SpeedOrDistance = result.SpeedOrDistance,
        Points = result.Points, IsPublished = result.IsPublished, ResultLabel = result.ResultLabel
    };

    /// <summary>Maps an event update.</summary>
    public static McpEventUpdateResponse ToMcpResponse(this EventUpdate update) => new()
    {
        Id = update.Id, EventId = update.EventId, EventName = update.Event?.Name,
        TournamentId = update.TournamentId, Message = update.Message, CreatedAt = update.CreatedAt
    };

    /// <summary>Maps an event.</summary>
    public static McpEventResponse ToMcpResponse(this Event evt) => new()
    {
        Id = evt.Id, TournamentId = evt.TournamentId, EventNumber = evt.EventNumber, Name = evt.Name,
        GenderGroup = evt.GenderGroup, ClassGroupNumber = evt.ClassGroupNumber, Category = evt.Category,
        Type = evt.Type, ScheduledTime = evt.ScheduledTime, Status = evt.Status, IsPublished = evt.IsPublished,
        PointSystem = evt.PointSystem, ParticipantMaxAge = evt.ParticipantMaxAge, ParticipantLimit = evt.ParticipantLimit,
        MaxParticipantsPerHouse = evt.MaxParticipantsPerHouse, Record = evt.Record, RecordHolder = evt.RecordHolder,
        Results = evt.Results.Select(result => result.ToMcpResponse()).ToList(),
        Updates = evt.Updates.Select(update => update.ToMcpResponse()).ToList()
    };

    /// <summary>Maps a house-leader assignment.</summary>
    public static McpHouseLeaderResponse ToMcpResponse(this HouseLeader houseLeader) => new()
    {
        Id = houseLeader.Id, HouseId = houseLeader.HouseId, HouseName = houseLeader.House?.Name, UserId = houseLeader.UserId
    };

    /// <summary>Maps an administrator dashboard.</summary>
    public static McpDashboardResponse ToMcpResponse(this AdminDashboardViewModel dashboard) => new()
    {
        ActiveTournamentId = dashboard.ActiveTournament?.Id, ActiveTournamentName = dashboard.ActiveTournament?.Name,
        TotalEvents = dashboard.TotalEvents, TotalParticipants = dashboard.TotalParticipants,
        TotalResults = dashboard.TotalResults, CompletedEvents = dashboard.ActiveTournamentStats?.CompletedEvents ?? 0,
        NewRecords = dashboard.ActiveTournamentStats?.NewRecords ?? 0,
        RecentUpdates = dashboard.RecentUpdates.Select(update => update.ToMcpResponse()).ToList(),
        RecentResults = dashboard.RecentResults.Select(result => result.ToMcpResponse()).ToList()
    };

    /// <summary>Maps a public dashboard.</summary>
    public static McpDashboardResponse ToMcpResponse(this PublicDashboardViewModel dashboard) => new()
    {
        ActiveTournamentId = dashboard.ActiveTournament?.Id, ActiveTournamentName = dashboard.ActiveTournament?.Name,
        TotalEvents = dashboard.TotalEvents, TotalParticipants = dashboard.TotalParticipants,
        TotalResults = dashboard.TotalResults, CompletedEvents = dashboard.CompletedEvents, NewRecords = dashboard.NewRecords,
        RecentUpdates = dashboard.Updates.Select(update => update.ToMcpResponse()).ToList()
    };

    /// <summary>Maps a standings row.</summary>
    public static McpStandingSummaryResponse ToMcpResponse(this TournamentHouseSummary summary) => new()
    {
        Id = summary.Id, TournamentId = summary.TournamentId, HouseId = summary.HouseId,
        Division = summary.Division, ClassGroupNumber = summary.ClassGroupNumber, Points = summary.Points
    };

    /// <summary>Maps a tournament without its related entities.</summary>
    public static McpTournamentResponse ToMcpResponse(this Tournament tournament) => new()
    {
        Id = tournament.Id, Name = tournament.Name, TournamentDate = tournament.TournamentDate,
        AgeDate = tournament.AgeDate, IsActive = tournament.IsActive
    };
}
