using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

/// <summary>Provides data access for house messages.</summary>
public class HouseMessageService : IHouseMessageService
{
    private readonly SportsDayDbContext _context;
    private readonly ILogger<HouseMessageService> _logger;

    /// <summary>Initializes the service.</summary>
    public HouseMessageService(SportsDayDbContext context, ILogger<HouseMessageService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<HouseMessage>> GetAllAsync()
    {
        try
        {
            return await _context.HouseMessages.AsNoTracking()
                .Include(message => message.House)
                .Where(message => !message.IsDeleted)
                .OrderByDescending(message => message.SentAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house messages");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<HouseMessage>> GetByHouseIdAsync(int houseId)
    {
        try
        {
            return await _context.HouseMessages.AsNoTracking()
                .Where(message => message.HouseId == houseId && !message.IsDeleted)
                .OrderByDescending(message => message.SentAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving messages for house {HouseId}", houseId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<HouseMessage?> GetByIdAsync(Guid id, bool includeDeleted = false)
    {
        try
        {
            return await _context.HouseMessages
                .FirstOrDefaultAsync(message => message.Id == id && (includeDeleted || !message.IsDeleted));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house message {MessageId}", id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<int> GetUnreadCountAsync(int houseId)
    {
        try
        {
            return await _context.HouseMessages.AsNoTracking()
                .CountAsync(message => message.HouseId == houseId && !message.IsDeleted && !message.IsRead);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving unread message count for house {HouseId}", houseId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<HouseMessage> CreateAsync(HouseMessage message)
    {
        try
        {
            message.Id = Guid.NewGuid();
            message.SentAt = DateTime.Now;
            message.CreatedAt = DateTime.Now;
            _context.HouseMessages.Add(message);
            await _context.SaveChangesAsync();
            return message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating message for house {HouseId}", message.HouseId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(HouseMessage message)
    {
        try
        {
            message.UpdatedAt = DateTime.Now;
            _context.HouseMessages.Update(message);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating house message {MessageId}", message.Id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task MarkAsReadAsync(Guid id, string updatedBy)
    {
        var message = await GetByIdAsync(id) ?? throw new KeyNotFoundException("House message not found.");
        if (!message.IsRead)
        {
            message.IsRead = true;
            message.UpdatedBy = updatedBy;
            await UpdateAsync(message);
        }
    }

    /// <inheritdoc />
    public async Task<int> MarkAllAsReadAsync(int houseId, string updatedBy)
    {
        try
        {
            var messages = await _context.HouseMessages
                .Where(message => message.HouseId == houseId && !message.IsDeleted && !message.IsRead)
                .ToListAsync();
            foreach (var message in messages)
            {
                message.IsRead = true;
                message.UpdatedAt = DateTime.Now;
                message.UpdatedBy = updatedBy;
            }
            await _context.SaveChangesAsync();
            return messages.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking all messages as read for house {HouseId}", houseId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task SoftDeleteAsync(Guid id, string updatedBy)
    {
        var message = await GetByIdAsync(id) ?? throw new KeyNotFoundException("House message not found.");
        message.IsDeleted = true;
        message.UpdatedBy = updatedBy;
        await UpdateAsync(message);
    }
}
