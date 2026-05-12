using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;

namespace nafCine.Controllers
{
    public class MovieController : Controller
    {
        private readonly NafCinemaContext _context;

        public MovieController(NafCinemaContext context)
        {
            _context = context;
        }

        // =========================
        // TRANG CHI TIẾT PHIM
        // =========================
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _context.Movies
                .Include(m => m.Showtimes)
                    .ThenInclude(s => s.Room)
                        .ThenInclude(r => r.Cinema)
                .FirstOrDefaultAsync(m => m.MovieId == id);

            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        // =========================
        // TRANG TÌM KIẾM PHIM
        // /Movie/Search?q=conan
        // =========================
        public async Task<IActionResult> Search(string? q)
        {
            var moviesQuery = _context.Movies
                .AsNoTracking()
                .Where(m => m.Status == "Đang chiếu");

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();

                moviesQuery = moviesQuery.Where(m =>
                    (m.Title != null && m.Title.Contains(q)) ||
                    (m.Genre != null && m.Genre.Contains(q)) ||
                    (m.Description != null && m.Description.Contains(q)) ||
                    (m.Director != null && m.Director.Contains(q)) ||
                    (m.Actors != null && m.Actors.Contains(q))
                );
            }

            var movies = await moviesQuery
                .OrderByDescending(m => m.MovieId)
                .ToListAsync();

            ViewBag.Keyword = q;

            return View(movies);
        }
    }
}