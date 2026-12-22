namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Authorizes mutations against house-owned resources.
/// </summary>
public interface IHouseAuthorizationService
{
    /// <summary>
    /// Ensures that a caller is an administrator or the leader assigned to the supplied house.
    /// </summary>
    Task EnsureCanManageHouseAsync(string? userId, bool isAdministrator, int houseId);
}
