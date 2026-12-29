using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SportsDay.Lib.Enums;

namespace SportsDay.Lib.Models;

public class Participant : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }

    [Required]
    [StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}";

    [Required]
    public int HouseId { get; set; }
    public House? House { get; set; }


    [Required]
    public Guid TournamentId { get; set; }
    [ValidateNever]
    public Tournament? Tournament { get; set; }

    /// <summary>
    /// Gets or sets the system-assigned sequential number for this participant within its tournament.
    /// </summary>
    public int ParticipantNumber { get; set; }

    public int Points { get; set; }

    [StringLength(500)]
    //THIS NOTE IS PUBLIC (e.g. form class)
    public string? Notes { get; set; }
    
    [Required]
    public DivisionType GenderGroup { get; set; }
    
    public DateTime DateOfBirth { get; set; }
    public int AgeInYears { get; set; }

    [Required]
    [StringLength(50)]
    public string AgeGroup { get; set; } = string.Empty;
    
    /// <summary>
    /// The class group number (0-4) corresponding to the EventClass enum.
    /// 0 = Open, 1 = Class 1, 2 = Class 2, 3 = Class 3, 4 = Class 4
    /// </summary>
    public int ClassGroupNumber { get; set; }
    /// <summary>
    /// The class group of the event.
    /// </summary>
    public string ClassGroupLabel
    {
        get
        {
            return (ClassGroupNumber == 0 ? "Open" : $"Class {ClassGroupNumber}");
        }
    } 


    public virtual ICollection<Result> Results { get; set; } = new List<Result>();
}
