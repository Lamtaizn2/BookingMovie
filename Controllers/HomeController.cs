using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;
using System.Diagnostics;

namespace nafCine.Controllers
{
    public class HomeController : Controller
    {
        private readonly NafCinemaContext _context;

        public HomeController(NafCinemaContext context)
        {
            _context = context;
        }

        // =========================
        // TRANG CHỦ USER
        // =========================
        public async Task<IActionResult> Index()
        {
            var hotMovies = await _context.Movies
                .AsNoTracking()
                .Where(m => m.Status == "Đang chiếu")
                .OrderByDescending(m => m.ReleaseDate)
                .ThenByDescending(m => m.MovieId)
                .Take(5)
                .ToListAsync();

            var nowShowingMovies = await _context.Movies
                .AsNoTracking()
                .Include(m => m.Showtimes)
                    .ThenInclude(s => s.Room)
                        .ThenInclude(r => r.Cinema)
                .Where(m => m.Status == "Đang chiếu")
                .OrderByDescending(m => m.MovieId)
                .ToListAsync();

            var cinemas = await _context.Cinemas
                .AsNoTracking()
                .OrderBy(c => c.CinemaName)
                .ToListAsync();

            ViewBag.HotMovies = hotMovies;
            ViewBag.Cinemas = cinemas;

            return View(nowShowingMovies);
        }

        // =========================
        // TRANG KHUYẾN MÃI
        // =========================
        public IActionResult Promotion()
        {
            return View();
        }

        // =========================
        // TRANG TỔ CHỨC SỰ KIỆN
        // =========================
        public IActionResult Event()
        {
            return View();
        }

        // =========================
        // TRANG GIỚI THIỆU
        // =========================
        public IActionResult About()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}