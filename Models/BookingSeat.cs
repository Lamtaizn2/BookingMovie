using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class BookingSeat
{
    public int BookingSeatId { get; set; }

    public int BookingId { get; set; }

    public int SeatId { get; set; }

    public decimal Price { get; set; }

    [ValidateNever]
    public virtual Booking Booking { get; set; } = null!;

    [ValidateNever]
    public virtual Seat Seat { get; set; } = null!;
}