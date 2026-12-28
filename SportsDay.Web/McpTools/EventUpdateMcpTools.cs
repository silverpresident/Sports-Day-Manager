using System.ComponentModel;
using Microsoft.AspNetCore.SignalR;
using ModelContextProtocol.Server;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Hubs;

namespace SportsDay.Web.McpTools;

/// <summary>
/// MCP tools for administrator management of event updates.
/// </summary>
[McpServerToolType]
public class EventUpdateMcpTools
{
    private readonly IEventUpdateService _eventUpdateService;
    private readonly IEventService _eventService;
    private readonly McpUserContext _userContext;
    private readonly McpAuthorizationService _authorizationService;
    private readonly IHubContext<SportsHub> _hubContext;

    /// <summary>Initializes the tool set.</summary>
    public EventUpdateMcpTools(IEventUpdateService eventUpdateService, IEventService eventService,
        McpUserContext userContext, McpAuthorizationService authorizationService, IHubContext<SportsHub> hubContext)
    {
        _eventUpdateService = eventUpdateService;
        _eventService = eventService;
        _userContext = userContext;
        _authorizationService = authorizationService;
        _hubContext = hubContext;
    }

    [McpServerTool(Name = "list_event_updates")]
    [Description("Lists event updates for a tournament. Requires Administrator role.")]
    public async Task<IEnumerable<McpEventUpdateResponse>> ListAsync(Guid tournamentId)
    {
        _authorizationService.RequireAdministrator("list_event_updates");
        return (await _eventUpdateService.GetByTournamentIdAsync(tournamentId))
            .Select(update => update.ToMcpResponse())
            .ToList();
    }

    [McpServerTool(Name = "get_event_update_by_id")]
    [Description("Gets an event update by ID. Requires Administrator role.")]
    public async Task<McpEventUpdateResponse?> GetByIdAsync(Guid eventUpdateId)
    {
        _authorizationService.RequireAdministrator("get_event_update_by_id");
        var update = await _eventUpdateService.GetByIdAsync(eventUpdateId);
        return update?.ToMcpResponse();
    }

    [McpServerTool(Name = "create_event_update")]
    [Description("Creates an update for an event. Requires Administrator role.")]
    public async Task<EventUpdate> CreateAsync(Guid eventId, string message)
    {
        _authorizationService.RequireAdministrator("create_event_update");
        var evt = await _eventService.GetByIdAsync(eventId) ?? throw new KeyNotFoundException("Event not found.");
        var eventUpdate = await _eventUpdateService.CreateAsync(new EventUpdate
        {
            EventId = eventId,
            TournamentId = evt.TournamentId,
            Message = message,
            CreatedBy = _userContext.UserName
        });
        await _hubContext.Clients.All.SendAsync("ReceiveEventUpdate", evt.Name, message);
        return eventUpdate;
    }

    [McpServerTool(Name = "update_event_update")]
    [Description("Updates an event update message. Requires Administrator role.")]
    public async Task<EventUpdate> UpdateAsync(Guid eventUpdateId, string message)
    {
        _authorizationService.RequireAdministrator("update_event_update");
        var eventUpdate = await _eventUpdateService.GetByIdAsync(eventUpdateId)
            ?? throw new KeyNotFoundException("Event update not found.");
        var evt = await _eventService.GetByIdAsync(eventUpdate.EventId)
            ?? throw new KeyNotFoundException("Event not found.");
        eventUpdate.Message = message;
        eventUpdate.UpdatedBy = _userContext.UserName;
        await _eventUpdateService.UpdateAsync(eventUpdate);
        await _hubContext.Clients.All.SendAsync("ReceiveEventUpdate", evt.Name, message);
        return eventUpdate;
    }

    [McpServerTool(Name = "delete_event_update")]
    [Description("Deletes an event update. Requires Administrator role.")]
    public async Task<string> DeleteAsync(Guid eventUpdateId)
    {
        _authorizationService.RequireAdministrator("delete_event_update");
        await _eventUpdateService.DeleteAsync(eventUpdateId);
        await _hubContext.Clients.All.SendAsync("ReceiveEventUpdate", "Event update", "Deleted");
        return $"Event update {eventUpdateId} deleted successfully.";
    }
}
