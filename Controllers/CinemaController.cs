using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;

namespace nafCine.Controllers
{
    public class CinemaController : Controller
    {
        private readonly NafCinemaContext _context;
        public CinemaController(NafCinemaContext context)
        {
            _context = context;
        }

        // Hiển thị danh sách rạp
        public async Task<IActionResult> Index()
        {
            var cinemas = await _context.Cinemas.ToListAsync();
            return View(cinemas);
        }

        // Trang chi tiết từng rạp nếu cần
        public async Task<IActionResult> Details(int id)
        {
            var cinema = await _context.Cinemas.FirstOrDefaultAsync(c => c.CinemaId == id);
            if (cinema == null)
            {
                return NotFound();
            }
            return View(cinema);
        }
    }
}