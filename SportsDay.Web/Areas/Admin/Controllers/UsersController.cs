using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsDay.Web.Models;
using SportsDay.Lib.Models;
using System.Security.Claims;

namespace SportsDay.Web.Areas.Admin.Controllers;

/// <summary>
/// Provides administrator management of Identity user accounts.
/// </summary>
public class UsersController : AdminBaseController
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ILogger<UsersController> _logger;

    /// <summary>Initializes a new instance of the <see cref="UsersController"/> class.</summary>
    public UsersController(
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ILogger<UsersController> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
    }

    /// <summary>Displays all user accounts.</summary>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var users = await _userManager.Users.AsNoTracking().OrderBy(user => user.UserName).ToListAsync();
            var models = new List<UserListItemViewModel>();
            foreach (var user in users)
            {
                models.Add(new UserListItemViewModel
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    DisplayName = (await _userManager.GetClaimsAsync(user))
                        .FirstOrDefault(claim => claim.Type == UserDisplayName.ClaimType)?.Value
                        ?? UserDisplayName.CreateDefault(user.UserName, user.Email),
                    Email = user.Email,
                    Roles = (await _userManager.GetRolesAsync(user)).ToList(),
                    IsEnabled = IsEnabled(user)
                });
            }

            return View(models);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving users for administration");
            TempData["Error"] = "Unable to retrieve user accounts.";
            return View(Array.Empty<UserListItemViewModel>());
        }
    }

    /// <summary>Displays the user creation form.</summary>
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(new CreateUserViewModel { AvailableRoles = await GetRoleNamesAsync() });
    }

    /// <summary>Creates a user account.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateRolesAsync(model);
            return View(model);
        }

        try
        {
            var userName = string.IsNullOrWhiteSpace(model.UserName) ? model.Email : model.UserName.Trim();
            var displayName = string.IsNullOrWhiteSpace(model.DisplayName)
                ? UserDisplayName.CreateDefault(userName, model.Email)
                : model.DisplayName.Trim();
            var user = new IdentityUser { UserName = userName, Email = model.Email, EmailConfirmed = true, LockoutEnabled = true };
            var result = string.IsNullOrWhiteSpace(model.Password)
                ? await _userManager.CreateAsync(user)
                : await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                AddErrors(result);
                await PopulateRolesAsync(model);
                return View(model);
            }

            result = await _userManager.AddClaimAsync(user, new Claim(
                UserDisplayName.ClaimType,
                displayName));
            if (!result.Succeeded)
            {
                AddErrors(result);
                await PopulateRolesAsync(model);
                return View(model);
            }

            result = await AssignRolesAsync(user, model.SelectedRoles);
            if (!result.Succeeded)
            {
                AddErrors(result);
                await PopulateRolesAsync(model);
                return View(model);
            }

            _logger.LogInformation("User {UserName} created by {Administrator}", user.UserName, User.Identity?.Name);
            TempData["Success"] = $"User {user.UserName} was created.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user {UserName}", model.UserName);
            ModelState.AddModelError(string.Empty, "Unable to create the user account.");
            await PopulateRolesAsync(model);
            return View(model);
        }
    }

    /// <summary>Displays the user edit form.</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        return View(new EditUserViewModel
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            DisplayName = (await _userManager.GetClaimsAsync(user))
                .FirstOrDefault(claim => claim.Type == UserDisplayName.ClaimType)?.Value
                ?? UserDisplayName.CreateDefault(user.UserName, user.Email),
            SelectedRoles = (await _userManager.GetRolesAsync(user)).ToList(),
            AvailableRoles = await GetRoleNamesAsync()
        });
    }

    /// <summary>Updates a user account.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulateRolesAsync(model);
            return View(model);
        }

        try
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (IsCurrentUser(user) && currentRoles.Contains("Administrator") && !model.SelectedRoles.Contains("Administrator"))
            {
                ModelState.AddModelError(nameof(model.SelectedRoles), "You cannot remove your own Administrator role.");
                await PopulateRolesAsync(model);
                return View(model);
            }
            if (currentRoles.Contains("Administrator") && !model.SelectedRoles.Contains("Administrator") &&
                await IsOnlyEnabledAdministratorAsync(user))
            {
                ModelState.AddModelError(nameof(model.SelectedRoles), "The only enabled Administrator must retain the Administrator role.");
                await PopulateRolesAsync(model);
                return View(model);
            }

            user.UserName = model.UserName;
            user.Email = model.Email;
            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                result = await ReplaceDisplayNameAsync(user, model.DisplayName);
            }
            if (result.Succeeded && !string.IsNullOrWhiteSpace(model.NewPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
            }
            if (result.Succeeded)
            {
                result = await UpdateRolesAsync(user, currentRoles, model.SelectedRoles);
            }
            if (result.Succeeded)
            {
                result = await _userManager.UpdateSecurityStampAsync(user);
            }
            if (!result.Succeeded)
            {
                AddErrors(result);
                await PopulateRolesAsync(model);
                return View(model);
            }

            _logger.LogInformation("User {UserName} updated by {Administrator}", user.UserName, User.Identity?.Name);
            TempData["Success"] = $"User {user.UserName} was updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user {UserId}", model.Id);
            ModelState.AddModelError(string.Empty, "Unable to update the user account.");
            await PopulateRolesAsync(model);
            return View(model);
        }
    }

    /// <summary>Disables a user account so it cannot sign in.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Disable(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        if (IsCurrentUser(user) || await IsOnlyEnabledAdministratorAsync(user))
        {
            TempData["Error"] = "The current or only enabled Administrator account cannot be disabled.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var result = await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            if (result.Succeeded)
            {
                result = await _userManager.UpdateSecurityStampAsync(user);
            }
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(Index));
            }

            _logger.LogInformation("User {UserName} disabled by {Administrator}", user.UserName, User.Identity?.Name);
            TempData["Success"] = $"User {user.UserName} was disabled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disabling user {UserId}", id);
            TempData["Error"] = "Unable to disable the user account.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Enables a previously disabled user account.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enable(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        try
        {
            var result = await _userManager.SetLockoutEndDateAsync(user, null);
            if (result.Succeeded)
            {
                result = await _userManager.ResetAccessFailedCountAsync(user);
            }
            if (result.Succeeded)
            {
                result = await _userManager.UpdateSecurityStampAsync(user);
            }
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(Index));
            }

            _logger.LogInformation("User {UserName} enabled by {Administrator}", user.UserName, User.Identity?.Name);
            TempData["Success"] = $"User {user.UserName} was enabled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enabling user {UserId}", id);
            TempData["Error"] = "Unable to enable the user account.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Deletes a user account that is no longer needed.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        if (IsCurrentUser(user) || await IsOnlyEnabledAdministratorAsync(user))
        {
            TempData["Error"] = "The current or only enabled Administrator account cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(Index));
            }

            _logger.LogInformation("User {UserName} deleted by {Administrator}", user.UserName, User.Identity?.Name);
            TempData["Success"] = $"User {user.UserName} was deleted.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user {UserId}", id);
            TempData["Error"] = "Unable to delete the user account.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static bool IsEnabled(IdentityUser user) => !user.LockoutEnd.HasValue || user.LockoutEnd <= DateTimeOffset.Now;

    private bool IsCurrentUser(IdentityUser user) => _userManager.GetUserId(User) == user.Id;

    private async Task<bool> IsOnlyEnabledAdministratorAsync(IdentityUser user)
    {
        if (!await _userManager.IsInRoleAsync(user, "Administrator"))
        {
            return false;
        }

        var administrators = await _userManager.GetUsersInRoleAsync("Administrator");
        return administrators.Count(IsEnabled) == 1 && IsEnabled(user);
    }

    private async Task<IReadOnlyCollection<string>> GetRoleNamesAsync() =>
        await _roleManager.Roles.AsNoTracking().OrderBy(role => role.Name).Select(role => role.Name!).ToListAsync();

    private async Task PopulateRolesAsync(CreateUserViewModel model) => model.AvailableRoles = await GetRoleNamesAsync();

    private async Task PopulateRolesAsync(EditUserViewModel model) => model.AvailableRoles = await GetRoleNamesAsync();

    private async Task<IdentityResult> AssignRolesAsync(IdentityUser user, IEnumerable<string> requestedRoles)
    {
        var validRoles = (await GetRoleNamesAsync()).Intersect(requestedRoles, StringComparer.OrdinalIgnoreCase).ToList();
        return validRoles.Count == 0 ? IdentityResult.Success : await _userManager.AddToRolesAsync(user, validRoles);
    }

    private async Task<IdentityResult> UpdateRolesAsync(IdentityUser user, IEnumerable<string> currentRoles, IEnumerable<string> requestedRoles)
    {
        var validRoles = (await GetRoleNamesAsync()).Intersect(requestedRoles, StringComparer.OrdinalIgnoreCase).ToList();
        var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles.Except(validRoles, StringComparer.OrdinalIgnoreCase));
        return removeResult.Succeeded ? await _userManager.AddToRolesAsync(user, validRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase)) : removeResult;
    }

    private async Task<IdentityResult> ReplaceDisplayNameAsync(IdentityUser user, string displayName)
    {
        var existingClaims = await _userManager.GetClaimsAsync(user);
        foreach (var claim in existingClaims.Where(claim => claim.Type == UserDisplayName.ClaimType))
        {
            var removeResult = await _userManager.RemoveClaimAsync(user, claim);
            if (!removeResult.Succeeded)
            {
                return removeResult;
            }
        }

        return await _userManager.AddClaimAsync(user, new Claim(UserDisplayName.ClaimType, displayName.Trim()));
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
