using System.ComponentModel;
using Microsoft.AspNetCore.SignalR;
using ModelContextProtocol.Server;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Hubs;

namespace SportsDay.Web.McpTools;

/// <summary>
/// MCP tools for rebuilding tournament standings summaries.
/// </summary>
[McpServerToolType]
public class StandingSummaryMcpTools
{
    private readonly IStandingSummaryService _standingSummaryService;
    private readonly IDashboardService _dashboardService;
    private readonly McpUserContext _userContext;
    private readonly McpAuthorizationService _authorizationService;
    private readonly IHubContext<SportsHub> _hubContext;

    /// <summary>Initializes the tool set.</summary>
    public StandingSummaryMcpTools(IStandingSummaryService standingSummaryService, IDashboardService dashboardService,
        McpUserContext userContext, McpAuthorizationService authorizationService, IHubContext<SportsHub> hubContext)
    {
        _standingSummaryService = standingSummaryService;
        _dashboardService = dashboardService;
        _userContext = userContext;
        _authorizationService = authorizationService;
        _hubContext = hubContext;
    }

    [McpServerTool(Name = "refresh_tournament_standings")]
    [Description("Rebuilds standings for a tournament, optionally for one division or house. Requires Administrator role.")]
    public async Task<IEnumerable<McpStandingSummaryResponse>> RefreshAsync(
        Guid tournamentId,
        DivisionType? division = null,
        int? houseId = null)
    {
        _authorizationService.RequireAdministrator("refresh_tournament_standings");
        var summaries = await _standingSummaryService.RefreshAsync(
            tournamentId, division, houseId, _userContext.UserName);
        _dashboardService.InvalidateCache();
        await _hubContext.Clients.All.SendAsync("ReceiveLeaderboardUpdate");
        return summaries.Select(summary => summary.ToMcpResponse()).ToList();
    }
}
