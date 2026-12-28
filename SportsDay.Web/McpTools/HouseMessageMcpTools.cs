using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools;

/// <summary>MCP tools for sending and managing house messages.</summary>
[McpServerToolType]
public class HouseMessageMcpTools
{
    private readonly IHouseMessageService _messageService;
    private readonly McpUserContext _userContext;
    private readonly McpAuthorizationService _authorizationService;

    /// <summary>Initializes the tool set.</summary>
    public HouseMessageMcpTools(IHouseMessageService messageService, McpUserContext userContext, McpAuthorizationService authorizationService)
    {
        _messageService = messageService;
        _userContext = userContext;
        _authorizationService = authorizationService;
    }

    [McpServerTool(Name = "list_house_messages")]
    [Description("Lists active messages for a house. Requires Administrator role or HouseLeader ownership of the house.")]
    public async Task<IEnumerable<HouseMessage>> ListAsync(int houseId)
    {
        await _authorizationService.RequireHouseManagementAsync(houseId, "list_house_messages");
        return await _messageService.GetByHouseIdAsync(houseId);
    }

    [McpServerTool(Name = "get_house_message_by_id")]
    [Description("Gets a house message by ID. Requires Administrator role or HouseLeader ownership.")]
    public async Task<HouseMessage> GetByIdAsync(Guid messageId)
    {
        var message = await _messageService.GetByIdAsync(messageId) ?? throw new KeyNotFoundException("House message not found.");
        await _authorizationService.RequireHouseManagementAsync(message.HouseId, "get_house_message_by_id");
        return message;
    }

    [McpServerTool(Name = "create_house_message")]
    [Description("Sends a Markdown message to a house. Requires Administrator role.")]
    public async Task<HouseMessage> CreateAsync(int houseId, string subject, string body, string? senderName = null)
    {
        _authorizationService.RequireAdministrator("create_house_message");
        return await _messageService.CreateAsync(new HouseMessage
        {
            HouseId = houseId, Subject = subject, Body = body,
            SenderName = senderName ?? _userContext.UserName, CreatedBy = _userContext.UserName
        });
    }

    [McpServerTool(Name = "update_house_message")]
    [Description("Updates a house message's subject and Markdown body. Requires Administrator role.")]
    public async Task<HouseMessage> UpdateAsync(Guid messageId, string subject, string body)
    {
        _authorizationService.RequireAdministrator("update_house_message");
        var message = await _messageService.GetByIdAsync(messageId) ?? throw new KeyNotFoundException("House message not found.");
        message.Subject = subject;
        message.Body = body;
        message.UpdatedBy = _userContext.UserName;
        await _messageService.UpdateAsync(message);
        return message;
    }

    [McpServerTool(Name = "mark_house_message_read")]
    [Description("Marks a house message as read. Requires Administrator role or HouseLeader ownership of its house.")]
    public async Task<HouseMessage> MarkReadAsync(Guid messageId)
    {
        var message = await _messageService.GetByIdAsync(messageId) ?? throw new KeyNotFoundException("House message not found.");
        await _authorizationService.RequireHouseManagementAsync(message.HouseId, "mark_house_message_read");
        await _messageService.MarkAsReadAsync(messageId, _userContext.UserName);
        return await _messageService.GetByIdAsync(messageId) ?? throw new KeyNotFoundException("House message not found.");
    }

    [McpServerTool(Name = "mark_all_house_messages_read")]
    [Description("Marks all active messages for a house as read. Requires Administrator role or HouseLeader ownership.")]
    public async Task<int> MarkAllReadAsync(int houseId)
    {
        await _authorizationService.RequireHouseManagementAsync(houseId, "mark_all_house_messages_read");
        return await _messageService.MarkAllAsReadAsync(houseId, _userContext.UserName);
    }

    [McpServerTool(Name = "delete_house_message")]
    [Description("Soft-deletes a house message. Requires Administrator role.")]
    public async Task<string> DeleteAsync(Guid messageId)
    {
        _authorizationService.RequireAdministrator("delete_house_message");
        await _messageService.SoftDeleteAsync(messageId, _userContext.UserName);
        return $"House message {messageId} deleted successfully.";
    }
}
