using System.ComponentModel.DataAnnotations;

namespace SportsDay.Web.Models;

/// <summary>
/// Represents an Identity user in the administrator user-management list.
/// </summary>
public class UserListItemViewModel
{
    /// <summary>Gets or sets the Identity user ID.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the user name.</summary>
    public string? UserName { get; set; }

    /// <summary>Gets or sets the user-facing display name.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Gets or sets the email address.</summary>
    public string? Email { get; set; }

    /// <summary>Gets or sets the user's assigned roles.</summary>
    public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>();

    /// <summary>Gets or sets whether the account can sign in.</summary>
    public bool IsEnabled { get; set; }
}

/// <summary>
/// Captures the information required to create an Identity user account.
/// </summary>
public class CreateUserViewModel
{
    /// <summary>Gets or sets the user name.</summary>
    [Display(Name = "User name")]
    public string? UserName { get; set; }

    /// <summary>Gets or sets the user-facing display name.</summary>
    [StringLength(100)]
    [Display(Name = "Display name")]
    public string? DisplayName { get; set; }

    /// <summary>Gets or sets the user's email address.</summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the initial password.</summary>
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string? Password { get; set; }

    /// <summary>Gets or sets the role names to assign.</summary>
    [Display(Name = "Roles")]
    public List<string> SelectedRoles { get; set; } = [];

    /// <summary>Gets or sets the roles available for assignment.</summary>
    public IReadOnlyCollection<string> AvailableRoles { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Captures editable Identity user account details.
/// </summary>
public class EditUserViewModel
{
    /// <summary>Gets or sets the Identity user ID.</summary>
    [Required]
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the user name.</summary>
    [Required]
    [Display(Name = "User name")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>Gets or sets the user's email address.</summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the user-facing display name.</summary>
    [Required]
    [StringLength(100)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Gets or sets an optional replacement password.</summary>
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string? NewPassword { get; set; }

    /// <summary>Gets or sets the role names to assign.</summary>
    [Display(Name = "Roles")]
    public List<string> SelectedRoles { get; set; } = [];

    /// <summary>Gets or sets the roles available for assignment.</summary>
    public IReadOnlyCollection<string> AvailableRoles { get; set; } = Array.Empty<string>();
}
