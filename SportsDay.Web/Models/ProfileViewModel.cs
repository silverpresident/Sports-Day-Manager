using System.ComponentModel.DataAnnotations;

namespace SportsDay.Web.Models;

/// <summary>
/// Captures the display name a user wants shown throughout the application.
/// </summary>
public class ProfileViewModel
{
    /// <summary>
    /// Gets or sets the name displayed to other users.
    /// </summary>
    [Required]
    [StringLength(100)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;
}
