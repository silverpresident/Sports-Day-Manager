using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SportsDay.Lib.Enums;

namespace SportsDay.Lib.Models;

public interface IEvent
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Event Name")]
    public string Name { get; set; } 
    
    [Required]
    public DivisionType GenderGroup { get; set; }
    /// <summary>
    /// The class group number (0-4) corresponding to the EventClass enum.
    /// 0 = Open, 1 = Class 1, 2 = Class 2, 3 = Class 3, 4 = Class 4
    /// </summary>

    [Required]
    public int ClassGroupNumber { get; set; }
    /// <summary>
    /// The class group of the event.
    /// </summary>
    [NotMapped]
    public string ClassGroupLabel
    {
        get
        {
            return (ClassGroupNumber == 0 ? "Open" : $"Class {ClassGroupNumber}");
        }
    }
    
    [NotMapped]
    public string Label
    {
        get
        {
            return  $"{GenderGroup} {ClassGroupLabel} {Name}";
        }
    }
}