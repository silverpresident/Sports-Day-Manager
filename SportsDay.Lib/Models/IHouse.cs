using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsDay.Lib.Models;

public interface IHouse
{
    [StringLength(50)]
    public string Name { get; set; } 

    [StringLength(20)]
    //Hex colour
    public string Color { get; set; } 
}
