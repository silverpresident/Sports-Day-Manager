using SportsDay.Lib.Models;

namespace SportsDay.Lib.Services.Interfaces;

/// <summary>Manages messages sent to houses.</summary>
public interface IHouseMessageService
{
    /// <summary>Gets all non-deleted messages with their target houses.</summary>
    Task<IEnumerable<HouseMessage>> GetAllAsync();

    /// <summary>Gets non-deleted messages for a house.</summary>
    Task<IEnumerable<HouseMessage>> GetByHouseIdAsync(int houseId);

    /// <summary>Gets a message by ID, including soft-deleted messages when requested.</summary>
    Task<HouseMessage?> GetByIdAsync(Guid id, bool includeDeleted = false);

    /// <summary>Gets the unread message count for a house.</summary>
    Task<int> GetUnreadCountAsync(int houseId);

    /// <summary>Creates and sends a house message.</summary>
    Task<HouseMessage> CreateAsync(HouseMessage message);

    /// <summary>Updates a house message.</summary>
    Task UpdateAsync(HouseMessage message);

    /// <summary>Marks a message as read.</summary>
    Task MarkAsReadAsync(Guid id, string updatedBy);

    /// <summary>Marks every active message for a house as read and returns the affected count.</summary>
    Task<int> MarkAllAsReadAsync(int houseId, string updatedBy);

    /// <summary>Soft-deletes a message.</summary>
    Task SoftDeleteAsync(Guid id, string updatedBy);
}
