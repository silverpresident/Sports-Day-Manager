using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.Workers;

namespace SportsDay.Web.McpTools;

/// <summary>
/// MCP tools for queueing background point-standings updates.
/// </summary>
[McpServerToolType]
public sealed class PointStandingsMcpTools
{
    private readonly IPointStandingsTriggerService _triggerService;
    private readonly McpUserContext _userContext;
    private readonly McpAuthorizationService _authorizationService;

    /// <summary>Initializes the tool set.</summary>
    public PointStandingsMcpTools(
        IPointStandingsTriggerService triggerService,
        McpUserContext userContext,
        McpAuthorizationService authorizationService)
    {
        _triggerService = triggerService;
        _userContext = userContext;
        _authorizationService = authorizationService;
    }

    [McpServerTool(Name = "queue_active_tournament_point_standings_update")]
    [Description("Queues a background rebuild of active-tournament point standings. Duplicate tournament requests are throttled for five minutes. Requires Administrator role.")]
    public Task<PointStandingsUpdateQueueResult> QueueActiveTournamentAsync()
    {
        _authorizationService.RequireAdministrator("queue_active_tournament_point_standings_update");
        return _triggerService.QueueActiveTournamentAsync(_userContext.UserName);
    }

    [McpServerTool(Name = "queue_house_point_standings_update")]
    [Description("Queues a background rebuild of one house's standings in the active tournament. Duplicate house requests are throttled for five minutes. Requires Administrator role.")]
    public Task<PointStandingsUpdateQueueResult> QueueHouseAsync(int houseId)
    {
        _authorizationService.RequireAdministrator("queue_house_point_standings_update");
        return _triggerService.QueueActiveTournamentHouseAsync(houseId, _userContext.UserName);
    }

    [McpServerTool(Name = "queue_athlete_point_standings_update")]
    [Description("Queues a background recalculation of an athlete's total points. Requires Administrator role.")]
    public Task<PointStandingsUpdateQueueResult> QueueAthleteAsync(Guid participantId)
    {
        _authorizationService.RequireAdministrator("queue_athlete_point_standings_update");
        return _triggerService.QueueParticipantAsync(participantId, _userContext.UserName);
    }

    [McpServerTool(Name = "queue_event_point_standings_update")]
    [Description("Queues a background recalculation of result point allocations for an event and its athletes. Requires Administrator role.")]
    public Task<PointStandingsUpdateQueueResult> QueueEventAsync(Guid eventId)
    {
        _authorizationService.RequireAdministrator("queue_event_point_standings_update");
        return _triggerService.QueueEventAsync(eventId, _userContext.UserName);
    }
}
