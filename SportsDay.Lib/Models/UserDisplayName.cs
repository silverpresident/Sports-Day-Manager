namespace SportsDay.Lib.Models;

/// <summary>
/// Provides the display-name claim used for Identity users.
/// </summary>
public static class UserDisplayName
{
    /// <summary>
    /// Gets the claim type used to persist a user's display name.
    /// </summary>
    public const string ClaimType = "display_name";

    /// <summary>
    /// Creates a safe default display name from a user name or email address.
    /// </summary>
    /// <param name="userName">The Identity user name.</param>
    /// <param name="email">The user's email address.</param>
    /// <returns>A display name that never includes an email domain.</returns>
    public static string CreateDefault(string? userName, string? email)
    {
        var source = !string.IsNullOrWhiteSpace(userName) ? userName : email;
        if (string.IsNullOrWhiteSpace(source))
        {
            return "User";
        }

        var atIndex = source.IndexOf('@');
        return (atIndex >= 0 ? source[..atIndex] : source).Trim();
    }
}
