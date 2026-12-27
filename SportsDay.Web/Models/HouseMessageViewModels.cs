using System.ComponentModel.DataAnnotations;

namespace SportsDay.Web.Models;

/// <summary>Input model for creating or editing a house message.</summary>
public class HouseMessageFormViewModel
{
    public Guid? Id { get; set; }

    [Required]
    [Display(Name = "House")]
    public int HouseId { get; set; }

    [Required]
    [StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Message")]
    public string Body { get; set; } = string.Empty;
}

/// <summary>Message data displayed in the administration interface.</summary>
public class AdminHouseMessageViewModel
{
    public Guid Id { get; set; }
    public int HouseId { get; set; }
    public string HouseName { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsRead { get; set; }
}

/// <summary>Message data displayed in the administration details view.</summary>
public class AdminHouseMessageDetailsViewModel : AdminHouseMessageViewModel
{
    public string BodyHtml { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Message data displayed to a house leader.</summary>
public class HouseLeaderMessageViewModel
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsRead { get; set; }
}
