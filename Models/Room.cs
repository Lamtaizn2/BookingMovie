using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class Room
{
    public int RoomId { get; set; }

    public int CinemaId { get; set; }

    public string RoomName { get; set; } = null!;

    public int TotalSeats { get; set; }

    [ValidateNever]
    public virtual Cinema Cinema { get; set; } = null!;

    [ValidateNever]
    public virtual ICollection<Seat> Seats { get; set; } = new List<Seat>();

    [ValidateNever]
    public virtual ICollection<Showtime> Showtimes { get; set; } = new List<Showtime>();
}