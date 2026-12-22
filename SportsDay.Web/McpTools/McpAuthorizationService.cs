using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools;

/// <summary>
/// Enforces authorization for MCP tool operations and records authorization decisions.
/// </summary>
public class McpAuthorizationService
{
    private readonly McpUserContext _userContext;
    private readonly IHouseLeaderService _houseLeaderService;
    private readonly ILogger<McpAuthorizationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="McpAuthorizationService"/> class.
    /// </summary>
    public McpAuthorizationService(
        McpUserContext userContext,
        IHouseLeaderService houseLeaderService,
        ILogger<McpAuthorizationService> logger)
    {
        _userContext = userContext;
        _houseLeaderService = houseLeaderService;
        _logger = logger;
    }

    /// <summary>
    /// Requires the current caller to be an administrator.
    /// </summary>
    public void RequireAdministrator(string operation)
    {
        if (_userContext.IsAdmin)
        {
            _logger.LogInformation("MCP operation {Operation} authorized for administrator {UserId}", operation, _userContext.UserId);
            return;
        }

        _logger.LogWarning("MCP operation {Operation} denied for user {UserId}", operation, _userContext.UserId);
        throw new UnauthorizedAccessException("Only Administrators can perform this operation.");
    }

    /// <summary>
    /// Requires the caller to be an administrator or the leader assigned to the supplied house.
    /// </summary>
    public async Task RequireHouseManagementAsync(int houseId, string operation)
    {
        if (_userContext.IsAdmin)
        {
            _logger.LogInformation("MCP operation {Operation} authorized for administrator {UserId} on house {HouseId}", operation, _userContext.UserId, houseId);
            return;
        }

        if (!string.IsNullOrEmpty(_userContext.UserId) &&
            await _houseLeaderService.IsUserHouseLeaderForHouseAsync(_userContext.UserId, houseId))
        {
            _logger.LogInformation("MCP operation {Operation} authorized for house leader {UserId} on house {HouseId}", operation, _userContext.UserId, houseId);
            return;
        }

        _logger.LogWarning("MCP operation {Operation} denied for user {UserId} on house {HouseId}", operation, _userContext.UserId, houseId);
        throw new UnauthorizedAccessException("You are not authorized to manage this house.");
    }
}
