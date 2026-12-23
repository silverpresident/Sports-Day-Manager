namespace SportsDay.Web.Models;

/// <summary>
/// Represents an Identity user and its assigned roles for MCP administration.
/// </summary>
public class McpUserViewModel
{
    /// <summary>Gets or sets the Identity user ID.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the user name.</summary>
    public string? UserName { get; set; }

    /// <summary>Gets or sets the email address.</summary>
    public string? Email { get; set; }

    /// <summary>Gets or sets the assigned roles.</summary>
    public IList<string> Roles { get; set; } = new List<string>();
}
