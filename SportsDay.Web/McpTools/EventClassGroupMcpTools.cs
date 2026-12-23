using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools;

/// <summary>
/// MCP tools for event class-group administration.
/// </summary>
[McpServerToolType]
public class EventClassGroupMcpTools
{
    private readonly IEventClassGroupService _classGroupService;
    private readonly McpUserContext _userContext;
    private readonly McpAuthorizationService _authorizationService;

    /// <summary>Initializes the tool set.</summary>
    public EventClassGroupMcpTools(IEventClassGroupService classGroupService, McpUserContext userContext,
        McpAuthorizationService authorizationService)
    {
        _classGroupService = classGroupService;
        _userContext = userContext;
        _authorizationService = authorizationService;
    }

    [McpServerTool(Name = "list_event_class_groups")]
    [Description("Lists configured event class groups. Requires Administrator role.")]
    public async Task<IEnumerable<EventClassGroup>> ListAsync()
    {
        _authorizationService.RequireAdministrator("list_event_class_groups");
        return await _classGroupService.GetAllClassGroupsAsync();
    }

    [McpServerTool(Name = "update_event_class_group")]
    [Description("Updates a class group's maximum participant age and description. Requires Administrator role.")]
    public async Task<EventClassGroup> UpdateAsync(int classGroupNumber, int maxParticipantAge, string? description = null)
    {
        _authorizationService.RequireAdministrator("update_event_class_group");
        var updated = await _classGroupService.UpdateClassGroupAsync(
            classGroupNumber, maxParticipantAge, description, _userContext.UserName);
        if (!updated)
        {
            throw new KeyNotFoundException("Event class group not found.");
        }

        return await _classGroupService.GetClassGroupByNumberAsync(classGroupNumber)
            ?? throw new KeyNotFoundException("Event class group not found.");
    }
}
