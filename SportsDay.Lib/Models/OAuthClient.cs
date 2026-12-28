using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsDay.Lib.Models;

/// <summary>Represents an OAuth client registered to use Sports Day services.</summary>
public class OAuthClient : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }

    [Required]
    [StringLength(128)]
    public string ClientId { get; set; } = string.Empty;

    [StringLength(200)]
    public string? ClientName { get; set; }

    [Required]
    public string RedirectUris { get; set; } = string.Empty;

    [Required]
    public string AllowedScopes { get; set; } = "mcp";

    [Required]
    public string AllowedGrantTypes { get; set; } = "authorization_code";

    [Required]
    [StringLength(64)]
    public string TokenEndpointAuthMethod { get; set; } = "none";

    [StringLength(128)]
    public string? ClientSecretHash { get; set; }

    [StringLength(450)]
    public string? ServiceUserId { get; set; }

    public bool IsActive { get; set; } = true;
}
