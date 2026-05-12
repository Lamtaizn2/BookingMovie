using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;

namespace nafCine.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RoomController : Controller
    {
        private readonly NafCinemaContext _context;

        public RoomController(NafCinemaContext context)
        {
            _context = context;
        }

        // ==================== DANH SÁCH PHÒNG ====================
        [HttpGet]
        public async Task<IActionResult> RoomList(int? cinemaId)
        {
            ViewBag.Cinemas = await _context.Cinemas.ToListAsync();

            var rooms = _context.Rooms.Include(r => r.Cinema).AsQueryable();

            if (cinemaId.HasValue && cinemaId > 0)
            {
                rooms = rooms.Where(r => r.CinemaId == cinemaId.Value);
                ViewBag.SelectedCinemaId = cinemaId.Value;
            }

            return View(await rooms.OrderBy(r => r.CinemaId).ThenBy(r => r.RoomName).ToListAsync());
        }

        // ==================== THÊM PHÒNG ====================
        [HttpGet]
        public async Task<IActionResult> CreateRoom(int? cinemaId)
        {
            ViewBag.Cinemas = await _context.Cinemas.ToListAsync();
            ViewBag.SelectedCinemaId = cinemaId;
            return View("RoomForm", new Room());
        }

        // ==================== SỬA PHÒNG ====================
        [HttpGet]
        public async Task<IActionResult> EditRoom(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            ViewBag.Cinemas = await _context.Cinemas.ToListAsync();
            return View("RoomForm", room);
        }

        // ==================== LƯU PHÒNG (THÊM/SỬA) ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveRoom(Room room)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra tên phòng có trùng trong cùng rạp không
                var exists = await _context.Rooms
                    .AnyAsync(r => r.CinemaId == room.CinemaId
                                && r.RoomName == room.RoomName
                                && r.RoomId != room.RoomId);

                if (exists)
                {
                    TempData["Error"] = "Tên phòng đã tồn tại trong rạp này!";
                    ViewBag.Cinemas = await _context.Cinemas.ToListAsync();
                    return View("RoomForm", room);
                }

                if (room.RoomId == 0)
                {
                    _context.Rooms.Add(room);
                    TempData["Success"] = "Thêm phòng thành công!";
                }
                else
                {
                    _context.Rooms.Update(room);
                    TempData["Success"] = "Cập nhật phòng thành công!";
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(RoomList), new { cinemaId = room.CinemaId });
            }

            ViewBag.Cinemas = await _context.Cinemas.ToListAsync();
            return View("RoomForm", room);
        }

        // ==================== XÓA PHÒNG ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRoom(int id)
        {
            var room = await _context.Rooms
                .Include(r => r.Showtimes)
                .Include(r => r.Seats)
                .FirstOrDefaultAsync(r => r.RoomId == id);

            if (room == null)
            {
                return NotFound();
            }

            // Kiểm tra xem phòng có đang được sử dụng không
            if (room.Showtimes != null && room.Showtimes.Any())
            {
                TempData["Error"] = "Không thể xóa phòng vì đã có suất chiếu!";
                return RedirectToAction(nameof(RoomList));
            }

            if (room.Seats != null && room.Seats.Any())
            {
                TempData["Error"] = "Không thể xóa phòng vì đã có ghế!";
                return RedirectToAction(nameof(RoomList));
            }

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Xóa phòng thành công!";
            return RedirectToAction(nameof(RoomList));
        }

        // ==================== XEM CHI TIẾT PHÒNG ====================
        [HttpGet]
        public async Task<IActionResult> RoomDetails(int id)
        {
            var room = await _context.Rooms
                .Include(r => r.Cinema)
                .Include(r => r.Seats)
                .FirstOrDefaultAsync(r => r.RoomId == id);

            if (room == null)
            {
                return NotFound();
            }

            return View(room);
        }
    }
}