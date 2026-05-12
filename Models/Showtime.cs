using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class Showtime
{
    public int ShowtimeId { get; set; }

    public int MovieId { get; set; }

    public int RoomId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public decimal BasePrice { get; set; }

    [ValidateNever]
    public virtual Movie Movie { get; set; } = null!;

    [ValidateNever]
    public virtual Room Room { get; set; } = null!;

    [ValidateNever]
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}