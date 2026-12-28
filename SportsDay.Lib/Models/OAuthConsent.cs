using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsDay.Lib.Models;

/// <summary>Records an OAuth authorization decision made by a user.</summary>
public class OAuthConsent : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }

    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    public string Scopes { get; set; } = "mcp";

    public bool IsGranted { get; set; }

    public DateTime DecidedAt { get; set; }
}
