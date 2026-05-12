using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class Booking
{
    public int BookingId { get; set; }

    public int UserId { get; set; }

    public int ShowtimeId { get; set; }

    public DateTime? BookingDate { get; set; } = DateTime.Now;

    public decimal TotalAmount { get; set; }

    
    public string? BookingStatus { get; set; } = "Pending";

    [ValidateNever]
    public virtual Showtime Showtime { get; set; } = null!;

    [ValidateNever]
    public virtual User User { get; set; } = null!;

    [ValidateNever]
    public virtual ICollection<BookingSeat> BookingSeats { get; set; } = new List<BookingSeat>();

    [ValidateNever]
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string BookingType { get; set; } = "Normal"; // Normal, Quick

    public string? Notes { get; set; }

    // Navigation property cho combos
    public virtual ICollection<BookingCombo>? BookingCombos { get; set; }
}