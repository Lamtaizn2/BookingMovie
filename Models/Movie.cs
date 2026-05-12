using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace nafCine.Models;

public partial class Movie
{
    public int MovieId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? Genre { get; set; }

    public int Duration { get; set; }

    public DateTime? ReleaseDate { get; set; }

    public string? PosterUrl { get; set; }

    public string? PosterImageUrl { get; set; }

    public string? TrailerUrl { get; set; }

    public string? Status { get; set; } = "Đang chiếu";

    public string? Director { get; set; }

    public string? Actors { get; set; }

    public string? AgeRating { get; set; }

    [ValidateNever]
    public virtual ICollection<Showtime> Showtimes { get; set; } = new List<Showtime>();
}