using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsDay.Lib.Models;

/// <summary>Represents a single-use OAuth authorization code stored as a hash.</summary>
public class OAuthAuthorizationCode : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }

    [Required]
    [StringLength(128)]
    public string CodeHash { get; set; } = string.Empty;

    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    public string RedirectUri { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string CodeChallenge { get; set; } = string.Empty;

    [Required]
    public string Scopes { get; set; } = "mcp";

    public DateTime ExpiresAt { get; set; }

    public DateTime? RedeemedAt { get; set; }
}
