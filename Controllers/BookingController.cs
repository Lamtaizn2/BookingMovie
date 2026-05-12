using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;
using System.Security.Claims;

namespace nafCine.Controllers
{
    [Authorize(Roles = "Customer,Admin")]
    public class BookingController : Controller
    {
        private readonly NafCinemaContext _context;

        public BookingController(NafCinemaContext context)
        {
            _context = context;
        }

        // ==============================
        // 1. HIỂN THỊ TRANG CHỌN GHẾ
        // ==============================
        [HttpGet]
        public async Task<IActionResult> SelectSeats(int showtimeId)
        {
            var showtime = await _context.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room)
                    .ThenInclude(r => r.Cinema)
                .Include(s => s.Room)
                    .ThenInclude(r => r.Seats)
                .FirstOrDefaultAsync(s => s.ShowtimeId == showtimeId);

            if (showtime == null)
            {
                return NotFound();
            }

            var bookedSeatIds = await _context.BookingSeats
                .Include(bs => bs.Booking)
                .Where(bs => bs.Booking.ShowtimeId == showtimeId
                          && bs.Booking.BookingStatus != "Đã hủy")
                .Select(bs => bs.SeatId)
                .ToListAsync();

            ViewBag.BookedSeatIds = bookedSeatIds;

            return View(showtime);
        }

        // ==============================
        // 2. XÁC NHẬN GHẾ ĐÃ CHỌN
        // Tạo Booking trạng thái Chờ thanh toán
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(int showtimeId, List<int> selectedSeatIds)
        {
            if (selectedSeatIds == null || selectedSeatIds.Count == 0)
            {
                TempData["Error"] = "Vui lòng chọn ít nhất một ghế.";
                return RedirectToAction("SelectSeats", new { showtimeId });
            }

            selectedSeatIds = selectedSeatIds.Distinct().ToList();

            var userId = GetCurrentUserId();

            if (userId == null)
            {
                TempData["Error"] = "Bạn cần đăng nhập trước khi đặt vé.";
                return RedirectToAction("Login", "Account");
            }

            var showtime = await _context.Showtimes
                .Include(s => s.Room)
                .FirstOrDefaultAsync(s => s.ShowtimeId == showtimeId);

            if (showtime == null)
            {
                return NotFound();
            }

            var seats = await _context.Seats
                .Where(s => selectedSeatIds.Contains(s.SeatId) && s.RoomId == showtime.RoomId)
                .ToListAsync();

            if (seats.Count != selectedSeatIds.Count)
            {
                TempData["Error"] = "Có ghế không hợp lệ. Vui lòng chọn lại.";
                return RedirectToAction("SelectSeats", new { showtimeId });
            }

            var alreadyBookedSeatIds = await _context.BookingSeats
                .Include(bs => bs.Booking)
                .Where(bs => bs.Booking.ShowtimeId == showtimeId
                          && bs.Booking.BookingStatus != "Đã hủy"
                          && selectedSeatIds.Contains(bs.SeatId))
                .Select(bs => bs.SeatId)
                .ToListAsync();

            if (alreadyBookedSeatIds.Any())
            {
                TempData["Error"] = "Một số ghế vừa được người khác đặt. Vui lòng chọn lại.";
                return RedirectToAction("SelectSeats", new { showtimeId });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                decimal totalAmount = 0;

                var booking = new Booking
                {
                    UserId = userId.Value,
                    ShowtimeId = showtimeId,
                    BookingDate = DateTime.Now,
                    BookingStatus = "Chờ thanh toán",
                    TotalAmount = 0
                };

                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync();

                foreach (var seat in seats)
                {
                    decimal seatPrice = showtime.BasePrice;

                    if (string.Equals(seat.SeatType, "VIP", StringComparison.OrdinalIgnoreCase))
                    {
                        seatPrice += 20000;
                    }

                    totalAmount += seatPrice;

                    var bookingSeat = new BookingSeat
                    {
                        BookingId = booking.BookingId,
                        SeatId = seat.SeatId,
                        Price = seatPrice
                    };

                    _context.BookingSeats.Add(bookingSeat);
                }

                booking.TotalAmount = totalAmount;

                var payment = new Payment
                {
                    BookingId = booking.BookingId,
                    PaymentMethod = null,
                    PaymentStatus = "Chưa thanh toán",
                    PaidAt = null
                };

                _context.Payments.Add(payment);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return RedirectToAction("Payment", new { bookingId = booking.BookingId });
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["Error"] = "Có lỗi xảy ra khi xác nhận vé. Vui lòng thử lại.";
                return RedirectToAction("SelectSeats", new { showtimeId });
            }
        }

        // ==============================
        // 3. TRANG CHỌN HÌNH THỨC THANH TOÁN + HIỆN QR
        // ==============================
        [HttpGet]
        public async Task<IActionResult> Payment(int bookingId)
        {
            var booking = await GetBookingDetail(bookingId);

            if (booking == null)
            {
                return NotFound();
            }

            if (!CanAccessBooking(booking))
            {
                return Forbid();
            }

            if (booking.BookingStatus == "Đã đặt")
            {
                return RedirectToAction("Success", new { bookingId });
            }

            return View(booking);
        }

        // ==============================
        // 4. SAU KHI CHỌN HÌNH THỨC THANH TOÁN
        // Lưu PaymentMethod, sau đó chuyển sang Review
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewPayment(int bookingId, string paymentMethod)
        {
            if (string.IsNullOrWhiteSpace(paymentMethod))
            {
                TempData["Error"] = "Vui lòng chọn hình thức thanh toán.";
                return RedirectToAction("Payment", new { bookingId });
            }

            var booking = await _context.Bookings
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                return NotFound();
            }

            if (!CanAccessBooking(booking))
            {
                return Forbid();
            }

            var payment = booking.Payments.FirstOrDefault();

            if (payment == null)
            {
                payment = new Payment
                {
                    BookingId = booking.BookingId
                };

                _context.Payments.Add(payment);
            }

            payment.PaymentMethod = paymentMethod;
            payment.PaymentStatus = "Đang chờ xác nhận";

            booking.BookingStatus = "Chờ xác nhận";

            await _context.SaveChangesAsync();

            return RedirectToAction("Review", new { bookingId });
        }

        // ==============================
        // 5. TRANG KIỂM TRA LẠI THÔNG TIN LẦN CUỐI
        // ==============================
        [HttpGet]
        public async Task<IActionResult> Review(int bookingId)
        {
            var booking = await GetBookingDetail(bookingId);

            if (booking == null)
            {
                return NotFound();
            }

            if (!CanAccessBooking(booking))
            {
                return Forbid();
            }

            if (booking.BookingStatus == "Đã đặt")
            {
                return RedirectToAction("Success", new { bookingId });
            }

            return View(booking);
        }

        // ==============================
        // 6. XÁC NHẬN ĐẶT VÉ THÀNH CÔNG
        // Sau bước này mới cập nhật Đã thanh toán + Đã đặt
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteBooking(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                return NotFound();
            }

            if (!CanAccessBooking(booking))
            {
                return Forbid();
            }

            var payment = booking.Payments.FirstOrDefault();

            if (payment == null || string.IsNullOrWhiteSpace(payment.PaymentMethod))
            {
                TempData["Error"] = "Vui lòng chọn hình thức thanh toán trước.";
                return RedirectToAction("Payment", new { bookingId });
            }

            payment.PaymentStatus = "Đã thanh toán";
            payment.PaidAt = DateTime.Now;

            booking.BookingStatus = "Đã đặt";

            await _context.SaveChangesAsync();

            return RedirectToAction("Success", new { bookingId });
        }

        // ==============================
        // 7. TRANG ĐẶT VÉ THÀNH CÔNG
        // Chỉ hiện nếu đã thanh toán
        // ==============================
        [HttpGet]
        public async Task<IActionResult> Success(int bookingId)
        {
            var booking = await GetBookingDetail(bookingId);

            if (booking == null)
            {
                return NotFound();
            }

            if (!CanAccessBooking(booking))
            {
                return Forbid();
            }

            var payment = booking.Payments.FirstOrDefault();

            if (payment == null || payment.PaymentStatus != "Đã thanh toán")
            {
                return RedirectToAction("Payment", new { bookingId });
            }

            return View(booking);
        }

        // ==============================
        // 8. VÉ CỦA TÔI
        // ==============================
        [HttpGet]
        public async Task<IActionResult> MyTickets()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var bookings = await _context.Bookings
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Movie)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Room)
                        .ThenInclude(r => r.Cinema)
                .Include(b => b.BookingSeats)
                    .ThenInclude(bs => bs.Seat)
                .Include(b => b.Payments)
                .Where(b => b.UserId == userId.Value)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(bookings);
        }

        // ==============================
        // 9. HỦY VÉ PHÍA USER
        // Chỉ cho hủy vé của chính mình và chưa qua giờ chiếu
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelMyTicket(int bookingId)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var booking = await _context.Bookings
                .Include(b => b.Showtime)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId.Value);

            if (booking == null)
            {
                return NotFound();
            }

            if (booking.BookingStatus == "Đã hủy")
            {
                return RedirectToAction("MyTickets");
            }

            if (booking.Showtime.StartTime <= DateTime.Now)
            {
                TempData["Error"] = "Không thể hủy vé vì suất chiếu đã bắt đầu hoặc đã kết thúc.";
                return RedirectToAction("MyTickets");
            }

            booking.BookingStatus = "Đã hủy";

            var payment = booking.Payments.FirstOrDefault();

            if (payment != null)
            {
                payment.PaymentStatus = "Đã hủy";
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Hủy vé thành công.";
            return RedirectToAction("MyTickets");
        }

        // ==============================
        // HÀM LẤY CHI TIẾT BOOKING
        // ==============================
        private async Task<Booking?> GetBookingDetail(int bookingId)
        {
            return await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Movie)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Room)
                        .ThenInclude(r => r.Cinema)
                .Include(b => b.BookingSeats)
                    .ThenInclude(bs => bs.Seat)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);
        }

        // ==============================
        // HÀM KIỂM TRA USER CÓ ĐƯỢC XEM BOOKING NÀY KHÔNG
        // Admin được xem tất cả, Customer chỉ xem vé của mình
        // ==============================
        private bool CanAccessBooking(Booking booking)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            var userId = GetCurrentUserId();

            return userId.HasValue && booking.UserId == userId.Value;
        }

        // ==============================
        // HÀM LẤY USER ID ĐANG ĐĂNG NHẬP
        // ==============================
        private int? GetCurrentUserId()
        {
            var claimUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (int.TryParse(claimUserId, out int idFromClaim))
            {
                return idFromClaim;
            }

            var sessionUserId = HttpContext.Session.GetInt32("UserId");

            if (sessionUserId.HasValue)
            {
                return sessionUserId.Value;
            }

            return null;
        }
    }
}