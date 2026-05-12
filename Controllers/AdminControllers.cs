using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace nafCine.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly NafCinemaContext _context;

        public AdminController(NafCinemaContext context)
        {
            _context = context;
        }

        // ==================== DASHBOARD ====================
        public async Task<IActionResult> Dashboard()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            ViewBag.TotalMovies = await _context.Movies.CountAsync();
            ViewBag.TotalCinemas = await _context.Cinemas.CountAsync();
            ViewBag.TotalRooms = await _context.Rooms.CountAsync();
            ViewBag.TotalShowtimes = await _context.Showtimes.CountAsync();

            ViewBag.TotalBookings = await _context.Bookings.CountAsync();

            ViewBag.SuccessBookings = await _context.Bookings
                .CountAsync(b => b.BookingStatus == "Confirmed" || b.BookingStatus == "Đã đặt");

            ViewBag.PendingBookings = await _context.Bookings
                .CountAsync(b => b.BookingStatus == "Pending" || b.BookingStatus == "Chờ thanh toán" || b.BookingStatus == "Chờ xác nhận");

            ViewBag.CancelledBookings = await _context.Bookings
                .CountAsync(b => b.BookingStatus == "Cancelled" || b.BookingStatus == "Đã hủy");

            ViewBag.TotalRevenue = await _context.Bookings
                .Where(b => b.BookingStatus == "Confirmed" || b.BookingStatus == "Đã đặt")
                .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;

            ViewBag.TodayRevenue = await _context.Bookings
                .Where(b => (b.BookingStatus == "Confirmed" || b.BookingStatus == "Đã đặt")
                            && b.BookingDate >= today
                            && b.BookingDate < tomorrow)
                .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;

            ViewBag.TodayBookings = await _context.Bookings
                .CountAsync(b => b.BookingDate >= today && b.BookingDate < tomorrow);

            var recentBookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Movie)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Room)
                        .ThenInclude(r => r.Cinema)
                .Include(b => b.Payments)
                .OrderByDescending(b => b.BookingDate)
                .Take(8)
                .ToListAsync();

            return View(recentBookings);
        }

        // ==================== QUẢN LÝ PHÒNG (ROOM) ====================
        public async Task<IActionResult> RoomList(int? cinemaId)
        {
            ViewBag.Cinemas = await _context.Cinemas.ToListAsync();

            var rooms = _context.Rooms.Include(r => r.Cinema).AsQueryable();
            if (cinemaId.HasValue && cinemaId > 0)
            {
                rooms = rooms.Where(r => r.CinemaId == cinemaId.Value);
            }

            return View(await rooms.OrderBy(r => r.CinemaId).ThenBy(r => r.RoomName).ToListAsync());
        }
    }
}