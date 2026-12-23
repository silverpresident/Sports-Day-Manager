using System.ComponentModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using SportsDay.Web.Models;

namespace SportsDay.Web.McpTools;

/// <summary>
/// MCP tools for Identity user and role inspection.
/// </summary>
[McpServerToolType]
public class UserMcpTools
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly McpAuthorizationService _authorizationService;

    /// <summary>Initializes the tool set.</summary>
    public UserMcpTools(UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager,
        McpAuthorizationService authorizationService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _authorizationService = authorizationService;
    }

    [McpServerTool(Name = "list_users_with_roles")]
    [Description("Lists Identity users and their assigned roles. Requires Administrator role.")]
    public async Task<IEnumerable<McpUserViewModel>> ListUsersWithRolesAsync()
    {
        _authorizationService.RequireAdministrator("list_users_with_roles");
        var users = await _userManager.Users.AsNoTracking().OrderBy(user => user.UserName).ToListAsync();
        var userViews = new List<McpUserViewModel>();
        foreach (var user in users)
        {
            userViews.Add(new McpUserViewModel
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                Roles = await _userManager.GetRolesAsync(user)
            });
        }

        return userViews;
    }

    [McpServerTool(Name = "list_roles")]
    [Description("Lists available Identity roles. Requires Administrator role.")]
    public async Task<IEnumerable<string>> ListRolesAsync()
    {
        _authorizationService.RequireAdministrator("list_roles");
        return await _roleManager.Roles.AsNoTracking().OrderBy(role => role.Name)
            .Select(role => role.Name!)
            .ToListAsync();
    }
}
