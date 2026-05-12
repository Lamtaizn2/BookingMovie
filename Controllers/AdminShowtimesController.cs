using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;

namespace nafCine.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminShowtimesController : Controller
    {
        private readonly NafCinemaContext _context;

        public AdminShowtimesController(NafCinemaContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var showtimes = await _context.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room)
                    .ThenInclude(r => r.Cinema)
                .OrderByDescending(s => s.StartTime)
                .ToListAsync();

            return View(showtimes);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            var showtime = new Showtime
            {
                StartTime = DateTime.Today.AddDays(1).AddHours(18),
                EndTime = DateTime.Today.AddDays(1).AddHours(20),
                BasePrice = 90000
            };

            return View(showtime);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Showtime showtime)
        {
            if (showtime.MovieId <= 0)
            {
                ModelState.AddModelError("MovieId", "Vui lòng chọn phim.");
            }

            if (showtime.RoomId <= 0)
            {
                ModelState.AddModelError("RoomId", "Vui lòng chọn phòng chiếu.");
            }

            if (showtime.EndTime <= showtime.StartTime)
            {
                ModelState.AddModelError("EndTime", "Giờ kết thúc phải lớn hơn giờ bắt đầu.");
            }

            if (showtime.BasePrice <= 0)
            {
                ModelState.AddModelError("BasePrice", "Giá vé phải lớn hơn 0.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(showtime.MovieId, showtime.RoomId);
                return View(showtime);
            }

            _context.Showtimes.Add(showtime);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm suất chiếu thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var showtime = await _context.Showtimes.FindAsync(id);

            if (showtime == null)
            {
                return NotFound();
            }

            await LoadDropdowns(showtime.MovieId, showtime.RoomId);

            return View(showtime);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Showtime showtime)
        {
            if (id != showtime.ShowtimeId)
            {
                return BadRequest();
            }

            if (showtime.MovieId <= 0)
            {
                ModelState.AddModelError("MovieId", "Vui lòng chọn phim.");
            }

            if (showtime.RoomId <= 0)
            {
                ModelState.AddModelError("RoomId", "Vui lòng chọn phòng chiếu.");
            }

            if (showtime.EndTime <= showtime.StartTime)
            {
                ModelState.AddModelError("EndTime", "Giờ kết thúc phải lớn hơn giờ bắt đầu.");
            }

            if (showtime.BasePrice <= 0)
            {
                ModelState.AddModelError("BasePrice", "Giá vé phải lớn hơn 0.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(showtime.MovieId, showtime.RoomId);
                return View(showtime);
            }

            var existingShowtime = await _context.Showtimes.FindAsync(id);

            if (existingShowtime == null)
            {
                return NotFound();
            }

            existingShowtime.MovieId = showtime.MovieId;
            existingShowtime.RoomId = showtime.RoomId;
            existingShowtime.StartTime = showtime.StartTime;
            existingShowtime.EndTime = showtime.EndTime;
            existingShowtime.BasePrice = showtime.BasePrice;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật suất chiếu thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var showtime = await _context.Showtimes
                .Include(s => s.Bookings)
                .FirstOrDefaultAsync(s => s.ShowtimeId == id);

            if (showtime == null)
            {
                return NotFound();
            }

            if (showtime.Bookings.Any())
            {
                TempData["Error"] = "Không thể xóa suất chiếu này vì đã có đơn đặt vé.";
                return RedirectToAction(nameof(Index));
            }

            _context.Showtimes.Remove(showtime);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Xóa suất chiếu thành công.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadDropdowns(int? selectedMovieId = null, int? selectedRoomId = null)
        {
            var movies = await _context.Movies
                .OrderBy(m => m.Title)
                .ToListAsync();

            var rooms = await _context.Rooms
                .Include(r => r.Cinema)
                .OrderBy(r => r.Cinema.CinemaName)
                .ThenBy(r => r.RoomName)
                .Select(r => new
                {
                    r.RoomId,
                    DisplayName = r.Cinema.CinemaName + " - " + r.RoomName
                })
                .ToListAsync();

            ViewBag.MovieId = new SelectList(movies, "MovieId", "Title", selectedMovieId);
            ViewBag.RoomId = new SelectList(rooms, "RoomId", "DisplayName", selectedRoomId);
        }
    }
}