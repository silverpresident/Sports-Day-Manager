using SportsDay.Lib.Models;

namespace SportsDay.Lib.Services.Interfaces;

public interface IHouseLeaderService
{
    Task<HouseLeader?> GetByUserIdAsync(string? userId);
    Task<HouseLeader?> GetByIdAsync(Guid id);
    Task<IEnumerable<HouseLeader>> GetAllAsync();
    Task<IEnumerable<HouseLeader>> GetByHouseIdAsync(int houseId);
    Task<bool> IsUserHouseLeaderAsync(string userId);
    Task<bool> IsUserHouseLeaderForHouseAsync(string userId, int houseId);
    Task<HouseLeader> CreateAsync(HouseLeader houseLeader);
    Task UpdateAsync(HouseLeader houseLeader);
    Task DeleteAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
    Task<List<int>> GetHousesByUserIdAsync(string? userId);

    /// <summary>
    /// Gets the identifier of the first enabled user with a house-leader assignment.
    /// </summary>
    /// <returns>The enabled house leader's Identity user identifier, or <see langword="null"/> when none exists.</returns>
    Task<string?> GetFirstActiveUserIdAsync();
}
