using System.ComponentModel.DataAnnotations;

namespace SportsDay.Web.Models;

/// <summary>
/// Represents the current user's account details.
/// </summary>
public class ProfileViewModel
{
    /// <summary>
    /// Gets or sets the user's sign-in name.
    /// </summary>
    [Display(Name = "User name")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user's email address.
    /// </summary>
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name displayed to other users.
    /// </summary>
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user's assigned roles.
    /// </summary>
    public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Captures a display-name change requested by the current user.
/// </summary>
public class ChangeDisplayNameViewModel
{
    /// <summary>
    /// Gets or sets the name displayed to other users.
    /// </summary>
    [Required]
    [StringLength(100)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;
}
