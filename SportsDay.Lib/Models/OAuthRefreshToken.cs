using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsDay.Lib.Models;

/// <summary>Represents a rotating OAuth refresh token stored as a hash.</summary>
public class OAuthRefreshToken : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }

    [Required]
    [StringLength(128)]
    public string TokenHash { get; set; } = string.Empty;

    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    public string Scopes { get; set; } = "mcp";

    public DateTime ExpiresAt { get; set; }

    public DateTime? RedeemedAt { get; set; }
}
