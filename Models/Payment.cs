using System;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class Payment
{
    public int PaymentId { get; set; }

    public int BookingId { get; set; }

    public string? PaymentMethod { get; set; }

    public string? PaymentStatus { get; set; } = "Chưa thanh toán";

    
    public decimal Amount { get; set; } = 0;

    public DateTime? PaidAt { get; set; }

    [ValidateNever]
    public virtual Booking Booking { get; set; } = null!;
}