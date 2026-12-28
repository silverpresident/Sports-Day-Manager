using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools;

/// <summary>Provides inexpensive MCP session and server discovery tools.</summary>
[McpServerToolType]
public class McpSystemMcpTools
{
    private readonly McpUserContext _userContext;
    private readonly ITournamentService _tournamentService;

    /// <summary>Initializes the system tool set.</summary>
    public McpSystemMcpTools(McpUserContext userContext, ITournamentService tournamentService)
    {
        _userContext = userContext;
        _tournamentService = tournamentService;
    }

    [McpServerTool(Name = "whoami")]
    [Description("Returns the authenticated MCP user's identity and permissions.")]
    public McpIdentityResponse WhoAmI()
    {
        return new McpIdentityResponse
        {
            UserId = _userContext.UserId, UserName = _userContext.UserName,
            IsAdministrator = _userContext.IsAdmin, IsHouseLeader = _userContext.IsHouseLeader,
            IsJudge = _userContext.IsJudge, IsScorekeeper = _userContext.IsScorekeeper
        };
    }

    [McpServerTool(Name = "get_server_info")]
    [Description("Returns the server version, MCP rate limit, and active tournament.")]
    public async Task<McpServerInfoResponse> GetServerInfoAsync()
    {
        var tournament = await _tournamentService.GetActiveTournamentAsync();
        return new McpServerInfoResponse
        {
            Version = typeof(McpSystemMcpTools).Assembly.GetName().Version?.ToString() ?? "unknown",
            McpPermitLimitPerMinute = 30, ActiveTournamentId = tournament?.Id, ActiveTournamentName = tournament?.Name
        };
    }
}

/// <summary>Authenticated MCP user information.</summary>
public sealed class McpIdentityResponse
{
    /// <summary>Identity user identifier.</summary>
    public string? UserId { get; init; }
    /// <summary>User name.</summary>
    public string UserName { get; init; } = string.Empty;
    /// <summary>Whether the user is an administrator.</summary>
    public bool IsAdministrator { get; init; }
    /// <summary>Whether the user is a house leader.</summary>
    public bool IsHouseLeader { get; init; }
    /// <summary>Whether the user is a judge.</summary>
    public bool IsJudge { get; init; }
    /// <summary>Whether the user is a scorekeeper.</summary>
    public bool IsScorekeeper { get; init; }
}

/// <summary>MCP server discovery information.</summary>
public sealed class McpServerInfoResponse
{
    /// <summary>Application version.</summary>
    public string Version { get; init; } = string.Empty;
    /// <summary>Maximum MCP requests accepted per client per minute.</summary>
    public int McpPermitLimitPerMinute { get; init; }
    /// <summary>Active tournament identifier.</summary>
    public Guid? ActiveTournamentId { get; init; }
    /// <summary>Active tournament name.</summary>
    public string? ActiveTournamentName { get; init; }
}
