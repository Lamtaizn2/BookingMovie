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
                .Where(m => m.Status == "Đang chiếu")
                .OrderByDescending(m => m.MovieId)
                .ToListAsync();

            ViewBag.HotMovies = hotMovies;

            return View(nowShowingMovies);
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