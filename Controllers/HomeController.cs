using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using nafCine.Models;
using System.Threading.Tasks;

namespace nafCine.Controllers
{
    public class HomeController : Controller
    {
        private readonly NafCinemaContext _context;
        public HomeController(NafCinemaContext context)
        {
            _context = context;
        }

        // Trang chủ: Hiển thị phim mới và phim đang chiếu
        public async Task<IActionResult> Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            ViewBag.TestUserId = userId;

            var movies = await _context.Movies.ToListAsync();
            return View(movies);
        }

    }
}