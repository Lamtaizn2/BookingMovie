using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class Cinema
{
    public int CinemaId { get; set; }

    public string CinemaName { get; set; } = null!;

    public string? Address { get; set; }

 
    public string? City { get; set; }

    public string? ContactInfo { get; set; }

    public string? MapLocation { get; set; }

    public string? District { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsActive { get; set; } = true;

    [ValidateNever]
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}