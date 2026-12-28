using System.ComponentModel;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol.Server;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools;

/// <summary>
/// MCP tools for administrator management of house-leader assignments.
/// </summary>
[McpServerToolType]
public class HouseLeaderMcpTools
{
    private readonly IHouseLeaderService _houseLeaderService;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly McpUserContext _userContext;
    private readonly McpAuthorizationService _authorizationService;

    /// <summary>Initializes the tool set.</summary>
    public HouseLeaderMcpTools(IHouseLeaderService houseLeaderService, UserManager<IdentityUser> userManager,
        McpUserContext userContext, McpAuthorizationService authorizationService)
    {
        _houseLeaderService = houseLeaderService;
        _userManager = userManager;
        _userContext = userContext;
        _authorizationService = authorizationService;
    }

    [McpServerTool(Name = "list_house_leaders")]
    [Description("Lists all house-leader assignments. Requires Administrator role.")]
    public async Task<IEnumerable<McpHouseLeaderResponse>> ListAsync()
    {
        _authorizationService.RequireAdministrator("list_house_leaders");
        return (await _houseLeaderService.GetAllAsync())
            .Select(houseLeader => houseLeader.ToMcpResponse())
            .ToList();
    }

    [McpServerTool(Name = "get_house_leader_by_id")]
    [Description("Gets a house-leader assignment by ID. Requires Administrator role.")]
    public async Task<McpHouseLeaderResponse?> GetByIdAsync(Guid houseLeaderId)
    {
        _authorizationService.RequireAdministrator("get_house_leader_by_id");
        var leader = await _houseLeaderService.GetByIdAsync(houseLeaderId);
        return leader?.ToMcpResponse();
    }

    [McpServerTool(Name = "create_house_leader")]
    [Description("Assigns an existing user as the leader of a house. Requires Administrator role.")]
    public async Task<HouseLeader> CreateAsync(int houseId, string userId)
    {
        _authorizationService.RequireAdministrator("create_house_leader");
        _ = await _userManager.FindByIdAsync(userId) ?? throw new KeyNotFoundException("User not found.");

        return await _houseLeaderService.CreateAsync(new HouseLeader
        {
            Id = Guid.NewGuid(),
            HouseId = houseId,
            UserId = userId,
            CreatedBy = _userContext.UserName
        });
    }

    [McpServerTool(Name = "update_house_leader")]
    [Description("Moves a house-leader assignment to a different house. Requires Administrator role.")]
    public async Task<HouseLeader> UpdateAsync(Guid houseLeaderId, int houseId)
    {
        _authorizationService.RequireAdministrator("update_house_leader");
        var houseLeader = await _houseLeaderService.GetByIdAsync(houseLeaderId)
            ?? throw new KeyNotFoundException("House leader not found.");
        houseLeader.HouseId = houseId;
        houseLeader.UpdatedBy = _userContext.UserName;
        await _houseLeaderService.UpdateAsync(houseLeader);
        return houseLeader;
    }

    [McpServerTool(Name = "delete_house_leader")]
    [Description("Deletes a house-leader assignment. Requires Administrator role.")]
    public async Task<string> DeleteAsync(Guid houseLeaderId)
    {
        _authorizationService.RequireAdministrator("delete_house_leader");
        await _houseLeaderService.DeleteAsync(houseLeaderId);
        return $"House leader {houseLeaderId} deleted successfully.";
    }
}
