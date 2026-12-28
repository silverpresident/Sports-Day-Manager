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

    [McpServerTool(Name = "create_user")]
    [Description("Creates an Identity user and optionally assigns roles. Requires Administrator role.")]
    public async Task<McpUserViewModel> CreateUserAsync(string email, string password, IEnumerable<string>? roles = null)
    {
        _authorizationService.RequireAdministrator("create_user");
        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
        var requestedRoles = roles?.Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? Array.Empty<string>();
        if (requestedRoles.Length > 0)
        {
            var roleResult = await _userManager.AddToRolesAsync(user, requestedRoles);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", roleResult.Errors.Select(error => error.Description)));
            }
        }
        return new McpUserViewModel { Id = user.Id, UserName = user.UserName, Email = user.Email, Roles = await _userManager.GetRolesAsync(user) };
    }

    [McpServerTool(Name = "assign_role")]
    [Description("Assigns a role to an Identity user. Requires Administrator role.")]
    public async Task<string> AssignRoleAsync(string userId, string role)
    {
        _authorizationService.RequireAdministrator("assign_role");
        var user = await _userManager.FindByIdAsync(userId) ?? throw new KeyNotFoundException("User not found.");
        var result = await _userManager.AddToRoleAsync(user, role);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        return $"Role {role} assigned to user {userId}.";
    }

    [McpServerTool(Name = "remove_role")]
    [Description("Removes a role from an Identity user. Requires Administrator role.")]
    public async Task<string> RemoveRoleAsync(string userId, string role)
    {
        _authorizationService.RequireAdministrator("remove_role");
        var user = await _userManager.FindByIdAsync(userId) ?? throw new KeyNotFoundException("User not found.");
        var result = await _userManager.RemoveFromRoleAsync(user, role);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        return $"Role {role} removed from user {userId}.";
    }
}
