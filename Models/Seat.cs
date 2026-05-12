using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class Seat
{
    public int SeatId { get; set; }

    public int RoomId { get; set; }

    public string SeatRow { get; set; } = null!;

    public int SeatNumber { get; set; }

    public string? SeatType { get; set; } = "Thường";

    [ValidateNever]
    public virtual Room Room { get; set; } = null!;

    [ValidateNever]
    public virtual ICollection<BookingSeat> BookingSeats { get; set; } = new List<BookingSeat>();
}