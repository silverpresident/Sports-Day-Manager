using Microsoft.AspNetCore.Identity;

namespace SportsDay.Lib.Services.Interfaces;

/// <summary>
/// Resolves the temporary, time-bounded users used for automated verification.
/// </summary>
public interface ITestUserService
{
    /// <summary>
    /// Gets the enabled test user selected by a fixed credential pair while the configured test-login window is open.
    /// </summary>
    /// <param name="email">The submitted email address.</param>
    /// <param name="password">The submitted password.</param>
    /// <returns>The selected Identity user, or <see langword="null"/> when the shortcut is unavailable.</returns>
    Task<IdentityUser?> GetAutomatedTestUserAsync(string email, string password);
}
