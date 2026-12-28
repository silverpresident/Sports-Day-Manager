using System.ComponentModel.DataAnnotations;

namespace SportsDay.Lib.Enums;

public enum EventStatus
{
    
    Registering,
    Closed,
    [Display(Name = "Called To Marshall")]
    CalledToMarshall,
    Marshalling,
    Marshalled,
    Scheduled,
    [Display(Name = "In Progress")]
    InProgress,
    Completed,
    Scored,
    Cancelled
}
