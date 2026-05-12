using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;

namespace nafCine.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminMoviesController : Controller
    {
        private readonly NafCinemaContext _context;

        public AdminMoviesController(NafCinemaContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var movies = await _context.Movies
                .Include(m => m.Showtimes)
                .OrderByDescending(m => m.MovieId)
                .ToListAsync();

            return View(movies);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Movie
            {
                Status = "Đang chiếu",
                ReleaseDate = DateTime.Today,
                Duration = 90
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Movie movie)
        {
            if (string.IsNullOrWhiteSpace(movie.Title))
            {
                ModelState.AddModelError("Title", "Vui lòng nhập tên phim.");
            }

            if (movie.Duration <= 0)
            {
                ModelState.AddModelError("Duration", "Thời lượng phim phải lớn hơn 0.");
            }

            if (!ModelState.IsValid)
            {
                return View(movie);
            }

            movie.Title = movie.Title.Trim();
            movie.Genre = movie.Genre?.Trim();
            movie.Director = movie.Director?.Trim();
            movie.Actors = movie.Actors?.Trim();
            movie.AgeRating = movie.AgeRating?.Trim();
            movie.Status = string.IsNullOrWhiteSpace(movie.Status) ? "Đang chiếu" : movie.Status.Trim();

            if (string.IsNullOrWhiteSpace(movie.PosterImageUrl) && !string.IsNullOrWhiteSpace(movie.PosterUrl))
            {
                movie.PosterImageUrl = movie.PosterUrl;
            }

            if (string.IsNullOrWhiteSpace(movie.PosterUrl) && !string.IsNullOrWhiteSpace(movie.PosterImageUrl))
            {
                movie.PosterUrl = movie.PosterImageUrl;
            }

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm phim thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _context.Movies.FindAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Movie movie)
        {
            if (id != movie.MovieId)
            {
                return BadRequest();
            }

            if (string.IsNullOrWhiteSpace(movie.Title))
            {
                ModelState.AddModelError("Title", "Vui lòng nhập tên phim.");
            }

            if (movie.Duration <= 0)
            {
                ModelState.AddModelError("Duration", "Thời lượng phim phải lớn hơn 0.");
            }

            if (!ModelState.IsValid)
            {
                return View(movie);
            }

            var existingMovie = await _context.Movies.FindAsync(id);

            if (existingMovie == null)
            {
                return NotFound();
            }

            existingMovie.Title = movie.Title.Trim();
            existingMovie.Description = movie.Description;
            existingMovie.Genre = movie.Genre?.Trim();
            existingMovie.Duration = movie.Duration;
            existingMovie.ReleaseDate = movie.ReleaseDate;
            existingMovie.PosterUrl = movie.PosterUrl;
            existingMovie.PosterImageUrl = movie.PosterImageUrl;
            existingMovie.TrailerUrl = movie.TrailerUrl;
            existingMovie.Status = string.IsNullOrWhiteSpace(movie.Status) ? "Đang chiếu" : movie.Status.Trim();
            existingMovie.Director = movie.Director?.Trim();
            existingMovie.Actors = movie.Actors?.Trim();
            existingMovie.AgeRating = movie.AgeRating?.Trim();

            if (string.IsNullOrWhiteSpace(existingMovie.PosterImageUrl) && !string.IsNullOrWhiteSpace(existingMovie.PosterUrl))
            {
                existingMovie.PosterImageUrl = existingMovie.PosterUrl;
            }

            if (string.IsNullOrWhiteSpace(existingMovie.PosterUrl) && !string.IsNullOrWhiteSpace(existingMovie.PosterImageUrl))
            {
                existingMovie.PosterUrl = existingMovie.PosterImageUrl;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật phim thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _context.Movies
                .Include(m => m.Showtimes)
                .FirstOrDefaultAsync(m => m.MovieId == id);

            if (movie == null)
            {
                return NotFound();
            }

            if (movie.Showtimes.Any())
            {
                TempData["Error"] = "Không thể xóa phim này vì phim đã có suất chiếu. Hãy xóa suất chiếu trước hoặc đổi trạng thái phim thành Ngừng chiếu.";
                return RedirectToAction(nameof(Index));
            }

            _context.Movies.Remove(movie);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Xóa phim thành công.";
            return RedirectToAction(nameof(Index));
        }
    }
}