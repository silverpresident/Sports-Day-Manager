using Microsoft.Extensions.Logging;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>
/// Provides the shared authorization rule for house-owned resources.
/// </summary>
public class HouseAuthorizationService : IHouseAuthorizationService
{
    private readonly IHouseLeaderService _houseLeaderService;
    private readonly ILogger<HouseAuthorizationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="HouseAuthorizationService"/> class.
    /// </summary>
    public HouseAuthorizationService(
        IHouseLeaderService houseLeaderService,
        ILogger<HouseAuthorizationService> logger)
    {
        _houseLeaderService = houseLeaderService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task EnsureCanManageHouseAsync(string? userId, bool isAdministrator, int houseId)
    {
        if (isAdministrator)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(userId) &&
            await _houseLeaderService.IsUserHouseLeaderForHouseAsync(userId, houseId))
        {
            return;
        }

        _logger.LogWarning("User {UserId} was denied mutation access to house {HouseId}", userId, houseId);
        throw new UnauthorizedAccessException("You are not authorized to manage this house.");
    }
}
