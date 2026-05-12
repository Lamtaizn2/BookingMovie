using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;
using System.Security.Claims;
using System.Text.Json;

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
        // 2. XÁC NHẬN ĐẶT VÉ (FORM SUBMIT) - NHẬN comboIds VÀ comboQuantities
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBookingForm(int showtimeId, List<int> selectedSeatIds, List<int> comboIds, List<int> comboQuantities)
        {
            System.Diagnostics.Debug.WriteLine("=== CONFIRM BOOKING FORM ===");
            System.Diagnostics.Debug.WriteLine($"showtimeId: {showtimeId}");
            System.Diagnostics.Debug.WriteLine($"selectedSeatIds count: {selectedSeatIds?.Count ?? 0}");
            System.Diagnostics.Debug.WriteLine($"comboIds count: {comboIds?.Count ?? 0}");
            System.Diagnostics.Debug.WriteLine($"comboQuantities count: {comboQuantities?.Count ?? 0}");

            // Kiểm tra ghế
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

            // Tạo danh sách combo từ 2 list comboIds và comboQuantities
            var selectedCombos = new List<SelectedCombo>();
            if (comboIds != null && comboQuantities != null && comboIds.Count == comboQuantities.Count)
            {
                for (int i = 0; i < comboIds.Count; i++)
                {
                    var combo = await _context.Combos.FindAsync(comboIds[i]);
                    if (combo != null && comboQuantities[i] > 0)
                    {
                        selectedCombos.Add(new SelectedCombo
                        {
                            ComboId = comboIds[i],
                            ComboName = combo.ComboName,
                            Price = combo.Price,
                            Quantity = comboQuantities[i]
                        });
                        System.Diagnostics.Debug.WriteLine($"Added combo {combo.ComboName} x{comboQuantities[i]}");
                    }
                }
            }

            System.Diagnostics.Debug.WriteLine($"Total combos to save: {selectedCombos.Count}");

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
                System.Diagnostics.Debug.WriteLine($"Booking created: {booking.BookingId}");

                // Lưu ghế đã chọn
                foreach (var seat in seats)
                {
                    decimal seatPrice = showtime.BasePrice;
                    if (string.Equals(seat.SeatType, "VIP", StringComparison.OrdinalIgnoreCase))
                    {
                        seatPrice += 20000;
                    }
                    totalAmount += seatPrice;

                    _context.BookingSeats.Add(new BookingSeat
                    {
                        BookingId = booking.BookingId,
                        SeatId = seat.SeatId,
                        Price = seatPrice
                    });
                }

                // Lưu combo đã chọn
                foreach (var selectedCombo in selectedCombos)
                {
                    var combo = await _context.Combos.FindAsync(selectedCombo.ComboId);
                    if (combo != null && selectedCombo.Quantity > 0)
                    {
                        var comboTotal = combo.Price * selectedCombo.Quantity;
                        totalAmount += comboTotal;

                        _context.BookingCombos.Add(new BookingCombo
                        {
                            BookingId = booking.BookingId,
                            ComboId = selectedCombo.ComboId,
                            Quantity = selectedCombo.Quantity,
                            UnitPrice = combo.Price
                        });
                        System.Diagnostics.Debug.WriteLine($"Saved combo: {combo.ComboName} x{selectedCombo.Quantity}");
                    }
                }

                booking.TotalAmount = totalAmount;

                _context.Payments.Add(new Payment
                {
                    BookingId = booking.BookingId,
                    PaymentMethod = null,
                    PaymentStatus = "Chưa thanh toán",
                    PaidAt = null,
                    Amount = totalAmount
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Kiểm tra sau khi lưu
                var savedCombos = await _context.BookingCombos
                    .Where(bc => bc.BookingId == booking.BookingId)
                    .ToListAsync();
                System.Diagnostics.Debug.WriteLine($"After save: {savedCombos.Count} combos in database");
                System.Diagnostics.Debug.WriteLine($"Total amount: {totalAmount}");
                System.Diagnostics.Debug.WriteLine($"Redirecting to Payment...");

                return RedirectToAction("Payment", new { bookingId = booking.BookingId });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                System.Diagnostics.Debug.WriteLine($"Exception: {ex.Message}");
                TempData["Error"] = "Có lỗi xảy ra khi xác nhận vé. Vui lòng thử lại.";
                return RedirectToAction("SelectSeats", new { showtimeId });
            }
        }

        // ==============================
        // 3. TRANG THANH TOÁN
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
                payment = new Payment { BookingId = booking.BookingId };
                _context.Payments.Add(payment);
            }

            payment.PaymentMethod = paymentMethod;
            payment.PaymentStatus = "Đang chờ xác nhận";
            booking.BookingStatus = "Chờ xác nhận";

            await _context.SaveChangesAsync();

            return RedirectToAction("Review", new { bookingId });
        }

        [HttpGet]
        public async Task<IActionResult> Review(int bookingId)
        {
            var booking = await GetBookingDetail(bookingId);
            if (booking == null) return NotFound();
            if (!CanAccessBooking(booking)) return Forbid();
            if (booking.BookingStatus == "Đã đặt") return RedirectToAction("Success", new { bookingId });
            return View(booking);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteBooking(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null) return NotFound();
            if (!CanAccessBooking(booking)) return Forbid();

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

        [HttpGet]
        public async Task<IActionResult> Success(int bookingId)
        {
            var booking = await GetBookingDetail(bookingId);
            if (booking == null) return NotFound();
            if (!CanAccessBooking(booking)) return Forbid();

            var payment = booking.Payments.FirstOrDefault();
            if (payment == null || payment.PaymentStatus != "Đã thanh toán")
            {
                return RedirectToAction("Payment", new { bookingId });
            }

            return View(booking);
        }

        [HttpGet]
        public async Task<IActionResult> MyTickets()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            var bookings = await _context.Bookings
                .Include(b => b.Showtime).ThenInclude(s => s.Movie)
                .Include(b => b.Showtime).ThenInclude(s => s.Room).ThenInclude(r => r.Cinema)
                .Include(b => b.BookingSeats).ThenInclude(bs => bs.Seat)
                .Include(b => b.BookingCombos).ThenInclude(bc => bc.Combo)
                .Include(b => b.Payments)
                .Where(b => b.UserId == userId.Value)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(bookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelMyTicket(int bookingId)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Login", "Account");

            var booking = await _context.Bookings
                .Include(b => b.Showtime)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId.Value);

            if (booking == null) return NotFound();
            if (booking.BookingStatus == "Đã hủy") return RedirectToAction("MyTickets");
            if (booking.Showtime.StartTime <= DateTime.Now)
            {
                TempData["Error"] = "Không thể hủy vé vì suất chiếu đã bắt đầu hoặc đã kết thúc.";
                return RedirectToAction("MyTickets");
            }

            booking.BookingStatus = "Đã hủy";
            var payment = booking.Payments.FirstOrDefault();
            if (payment != null) payment.PaymentStatus = "Đã hủy";

            await _context.SaveChangesAsync();
            TempData["Success"] = "Hủy vé thành công.";
            return RedirectToAction("MyTickets");
        }

        private async Task<Booking?> GetBookingDetail(int bookingId)
        {
            return await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Showtime).ThenInclude(s => s.Movie)
                .Include(b => b.Showtime).ThenInclude(s => s.Room).ThenInclude(r => r.Cinema)
                .Include(b => b.BookingSeats).ThenInclude(bs => bs.Seat)
                .Include(b => b.BookingCombos).ThenInclude(bc => bc.Combo)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);
        }

        private bool CanAccessBooking(Booking booking)
        {
            if (User.IsInRole("Admin")) return true;
            var userId = GetCurrentUserId();
            return userId.HasValue && booking.UserId == userId.Value;
        }

        private int? GetCurrentUserId()
        {
            var claimUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(claimUserId, out int idFromClaim)) return idFromClaim;
            var sessionUserId = HttpContext.Session.GetInt32("UserId");
            return sessionUserId;
        }
    }

    public class SelectedCombo
    {
        public int ComboId { get; set; }
        public string ComboName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }
}