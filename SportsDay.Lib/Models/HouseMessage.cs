using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SportsDay.Lib.Models;

/// <summary>Represents a message sent to a house by an administrator or the system.</summary>
public class HouseMessage : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string SenderName { get; set; } = "System";

    public DateTime SentAt { get; set; }

    public bool IsRead { get; set; }

    public bool IsDeleted { get; set; }

    [Required]
    public int HouseId { get; set; }

    [ForeignKey(nameof(HouseId))]
    [ValidateNever]
    public virtual House House { get; set; } = null!;
}
