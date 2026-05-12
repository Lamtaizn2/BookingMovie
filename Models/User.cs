using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class User
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = null!;

    public string? Role { get; set; } = "Customer";

    public DateTime? CreatedAt { get; set; } = DateTime.Now;

    [ValidateNever]
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}