using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;
using System.Linq;
using System.Threading.Tasks;

namespace nafCine.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CinemaController : Controller
    {
        private readonly NafCinemaContext _context;

        public CinemaController(NafCinemaContext context)
        {
            _context = context;
        }

        // Danh sách rạp
        public async Task<IActionResult> CinemaList()
        {
            var cinemas = await _context.Cinemas
                .Include(c => c.Rooms)
                .OrderBy(c => c.City)
                .ThenBy(c => c.CinemaName)
                .ToListAsync();
            return View(cinemas);
        }

        // Form thêm rạp
        [HttpGet]
        public IActionResult CreateCinema()
        {
            return View("CinemaForm", new Cinema());
        }

        // Form sửa rạp
        [HttpGet]
        public async Task<IActionResult> EditCinema(int id)
        {
            var cinema = await _context.Cinemas.FindAsync(id);
            if (cinema == null)
            {
                return NotFound();
            }
            return View("CinemaForm", cinema);
        }

        // Lưu rạp (thêm/sửa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCinema(Cinema cinema)
        {
            if (ModelState.IsValid)
            {
                if (cinema.CinemaId == 0)
                {
                    _context.Cinemas.Add(cinema);
                    TempData["Success"] = "Thêm rạp thành công!";
                }
                else
                {
                    _context.Cinemas.Update(cinema);
                    TempData["Success"] = "Cập nhật rạp thành công!";
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(CinemaList));
            }
            return View("CinemaForm", cinema);
        }

        // Xóa rạp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCinema(int id)
        {
            var cinema = await _context.Cinemas
                .Include(c => c.Rooms)
                .FirstOrDefaultAsync(c => c.CinemaId == id);

            if (cinema != null)
            {
                if (cinema.Rooms != null && cinema.Rooms.Any())
                {
                    TempData["Error"] = $"Không thể xóa rạp vì còn {cinema.Rooms.Count} phòng chiếu!";
                    return RedirectToAction(nameof(CinemaList));
                }

                _context.Cinemas.Remove(cinema);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Xóa rạp thành công!";
            }
            return RedirectToAction(nameof(CinemaList));
        }

        // Chi tiết rạp 
        public async Task<IActionResult> Details(int id)
        {
            var cinema = await _context.Cinemas
                .Include(c => c.Rooms)
                .FirstOrDefaultAsync(c => c.CinemaId == id);

            if (cinema == null)
            {
                return NotFound();
            }
            return View(cinema);
        }
    }
}