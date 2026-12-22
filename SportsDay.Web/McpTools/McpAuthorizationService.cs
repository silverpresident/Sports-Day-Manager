using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools;

/// <summary>
/// Enforces authorization for MCP tool operations and records authorization decisions.
/// </summary>
public class McpAuthorizationService
{
    private readonly McpUserContext _userContext;
    private readonly IHouseAuthorizationService _houseAuthorizationService;
    private readonly ILogger<McpAuthorizationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="McpAuthorizationService"/> class.
    /// </summary>
    public McpAuthorizationService(
        McpUserContext userContext,
        IHouseAuthorizationService houseAuthorizationService,
        ILogger<McpAuthorizationService> logger)
    {
        _userContext = userContext;
        _houseAuthorizationService = houseAuthorizationService;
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

        try
        {
            await _houseAuthorizationService.EnsureCanManageHouseAsync(_userContext.UserId, false, houseId);
            _logger.LogInformation("MCP operation {Operation} authorized for house leader {UserId} on house {HouseId}", operation, _userContext.UserId, houseId);
            return;
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("MCP operation {Operation} denied for user {UserId} on house {HouseId}", operation, _userContext.UserId, houseId);
            throw;
        }
    }
}
