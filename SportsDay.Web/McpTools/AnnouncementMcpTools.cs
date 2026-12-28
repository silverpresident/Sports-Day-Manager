using System.ComponentModel;
using Microsoft.AspNetCore.SignalR;
using ModelContextProtocol.Server;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Hubs;

namespace SportsDay.Web.McpTools;

/// <summary>
/// MCP tools for administrator management of announcements.
/// </summary>
[McpServerToolType]
public class AnnouncementMcpTools
{
    private readonly IAnnouncementService _announcementService;
    private readonly McpUserContext _userContext;
    private readonly McpAuthorizationService _authorizationService;
    private readonly IHubContext<SportsHub> _hubContext;

    /// <summary>Initializes the tool set.</summary>
    public AnnouncementMcpTools(IAnnouncementService announcementService, McpUserContext userContext,
        McpAuthorizationService authorizationService, IHubContext<SportsHub> hubContext)
    {
        _announcementService = announcementService;
        _userContext = userContext;
        _authorizationService = authorizationService;
        _hubContext = hubContext;
    }

    [McpServerTool(Name = "list_announcements")]
    [Description("Lists announcements for a tournament. Requires Administrator role.")]
    public async Task<IEnumerable<Announcement>> ListAsync(Guid tournamentId)
    {
        _authorizationService.RequireAdministrator("list_announcements");
        return await _announcementService.GetByTournamentIdAsync(tournamentId);
    }

    [McpServerTool(Name = "get_announcement_by_id")]
    [Description("Gets an announcement by ID. Requires Administrator role.")]
    public async Task<Announcement?> GetByIdAsync(Guid announcementId)
    {
        _authorizationService.RequireAdministrator("get_announcement_by_id");
        return await _announcementService.GetByIdAsync(announcementId);
    }

    [McpServerTool(Name = "create_announcement")]
    [Description("Creates a tournament announcement. Requires Administrator role.")]
    public async Task<Announcement> CreateAsync(Guid tournamentId, string body, AnnouncementPriority priority,
        string? tag = null, DateTime? expiresAt = null, bool isEnabled = true)
    {
        _authorizationService.RequireAdministrator("create_announcement");
        var announcement = await _announcementService.CreateAsync(new Announcement
        {
            TournamentId = tournamentId,
            Body = body,
            Tag = tag ?? string.Empty,
            Priority = priority,
            ExpiresAt = expiresAt,
            IsEnabled = isEnabled,
            CreatedBy = _userContext.UserName
        });
        await _hubContext.Clients.All.SendAsync("ReceiveAnnouncement");
        return announcement;
    }

    [McpServerTool(Name = "update_announcement")]
    [Description("Updates an announcement. Requires Administrator role.")]
    public async Task<Announcement> UpdateAsync(Guid announcementId, string body, AnnouncementPriority priority,
        string? tag = null, DateTime? expiresAt = null, bool isEnabled = true)
    {
        _authorizationService.RequireAdministrator("update_announcement");
        var announcement = await _announcementService.GetByIdAsync(announcementId)
            ?? throw new KeyNotFoundException("Announcement not found.");
        announcement.Body = body;
        announcement.Priority = priority;
        announcement.Tag = tag ?? string.Empty;
        announcement.ExpiresAt = expiresAt;
        announcement.IsEnabled = isEnabled;
        announcement.UpdatedBy = _userContext.UserName;
        await _announcementService.UpdateAsync(announcement);
        await _hubContext.Clients.All.SendAsync("ReceiveAnnouncement");
        return announcement;
    }

    [McpServerTool(Name = "delete_announcement")]
    [Description("Deletes an announcement. Requires Administrator role.")]
    public async Task<string> DeleteAsync(Guid announcementId)
    {
        _authorizationService.RequireAdministrator("delete_announcement");
        await _announcementService.DeleteAsync(announcementId);
        await _hubContext.Clients.All.SendAsync("ReceiveAnnouncement");
        return $"Announcement {announcementId} deleted successfully.";
    }
}
