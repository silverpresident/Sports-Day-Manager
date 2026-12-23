using System.ComponentModel.DataAnnotations;

namespace SportsDay.Lib.Enums;

public enum EventClass
{
    Open = 0,
    [Display(Name = "Class 1")]
    Class1 = 1,
    [Display(Name = "Class 2")]
    Class2 = 2,
    [Display(Name = "Class 3")]
    Class3 = 3,
    [Display(Name = "Class 4")]
    Class4 = 4
}
