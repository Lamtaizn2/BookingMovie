using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nafCine.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace nafCine.Controllers
{

	[AllowAnonymous]
	public class ComboController : Controller
	{
		private readonly NafCinemaContext _context;
		private readonly IWebHostEnvironment _webHostEnvironment;

		public ComboController(NafCinemaContext context, IWebHostEnvironment webHostEnvironment)
		{
			_context = context;
			_webHostEnvironment = webHostEnvironment;
		}

		// ==================== DANH SÁCH COMBO ====================
		// GET: Combo/ComboList
		public async Task<IActionResult> ComboList()
		{
			var combos = await _context.Combos
				.OrderBy(c => c.Price)
				.ToListAsync();
			return View("~/Views/Cinema/ComboList.cshtml", combos);
		}

		// ==================== THÊM COMBO ====================
		// GET: Combo/CreateCombo
		[HttpGet]
		public IActionResult CreateCombo()
		{
			return View("~/Views/Cinema/ComboForm.cshtml", new Combo());
		}

		// ==================== SỬA COMBO ====================
		// GET: Combo/EditCombo/{id}
		[HttpGet]
		public async Task<IActionResult> EditCombo(int id)
		{
			var combo = await _context.Combos.FindAsync(id);
			if (combo == null)
			{
				return NotFound();
			}
			return View("~/Views/Cinema/ComboForm.cshtml", combo);
		}

		// ==================== LƯU COMBO (THÊM/SỬA) ====================
		// POST: Combo/SaveCombo
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> SaveCombo(Combo combo, IFormFile imageFile, string PriceInput)
		{
			if (!string.IsNullOrEmpty(PriceInput))
			{
				var cleanPrice = new string(PriceInput.Where(c => char.IsDigit(c)).ToArray());
				if (decimal.TryParse(cleanPrice, out decimal priceValue))
				{
					combo.Price = priceValue;
				}
			}

			if (string.IsNullOrWhiteSpace(combo.ComboName))
			{
				ModelState.AddModelError("ComboName", "Tên combo không được để trống");
				return View("~/Views/Cinema/ComboForm.cshtml", combo);
			}

			if (combo.Price <= 0)
			{
				ModelState.AddModelError("Price", "Giá combo phải lớn hơn 0");
				return View("~/Views/Cinema/ComboForm.cshtml", combo);
			}

			if (imageFile != null && imageFile.Length > 0)
			{
				try
				{
					var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
					var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

					if (!allowedExtensions.Contains(fileExtension))
					{
						ModelState.AddModelError("", "Chỉ chấp nhận file ảnh định dạng: JPG, JPEG, PNG, GIF, WEBP");
						return View("~/Views/Cinema/ComboForm.cshtml", combo);
					}

					if (imageFile.Length > 5 * 1024 * 1024)
					{
						ModelState.AddModelError("", "File ảnh không được vượt quá 5MB");
						return View("~/Views/Cinema/ComboForm.cshtml", combo);
					}

					string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "combos");
					if (!Directory.Exists(uploadFolder))
					{
						Directory.CreateDirectory(uploadFolder);
					}

					if (combo.ComboId != 0 && !string.IsNullOrEmpty(combo.ImageUrl))
					{
						var oldImagePath = Path.Combine(_webHostEnvironment.WebRootPath,
							combo.ImageUrl.TrimStart('/'));
						if (System.IO.File.Exists(oldImagePath) &&
							!combo.ImageUrl.Contains("placeholder") &&
							!combo.ImageUrl.Contains("default"))
						{
							System.IO.File.Delete(oldImagePath);
						}
					}

					string uniqueFileName = $"{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{fileExtension}";
					string filePath = Path.Combine(uploadFolder, uniqueFileName);

					using (var fileStream = new FileStream(filePath, FileMode.Create))
					{
						await imageFile.CopyToAsync(fileStream);
					}

					combo.ImageUrl = $"/images/combos/{uniqueFileName}";
				}
				catch (Exception ex)
				{
					ModelState.AddModelError("", $"Lỗi khi upload ảnh: {ex.Message}");
					return View("~/Views/Cinema/ComboForm.cshtml", combo);
				}
			}
			else if (combo.ComboId == 0 && string.IsNullOrEmpty(combo.ImageUrl))
			{
				combo.ImageUrl = "/images/placeholder.png";
			}

			try
			{
				if (combo.ComboId == 0)
				{
					_context.Combos.Add(combo);
					await _context.SaveChangesAsync();
					TempData["Success"] = "Thêm combo thành công!";
				}
				else
				{
					var existingCombo = await _context.Combos.FindAsync(combo.ComboId);
					if (existingCombo != null)
					{
						existingCombo.ComboName = combo.ComboName;
						existingCombo.Price = combo.Price;
						existingCombo.Description = combo.Description;
						existingCombo.IsActive = combo.IsActive;

						if (!string.IsNullOrEmpty(combo.ImageUrl) &&
							combo.ImageUrl != existingCombo.ImageUrl)
						{
							existingCombo.ImageUrl = combo.ImageUrl;
						}

						await _context.SaveChangesAsync();
						TempData["Success"] = "Cập nhật combo thành công!";
					}
				}
				return RedirectToAction(nameof(ComboList));
			}
			catch (Exception ex)
			{
				ModelState.AddModelError("", $"Lỗi khi lưu dữ liệu: {ex.Message}");
				return View("~/Views/Cinema/ComboForm.cshtml", combo);
			}
		}

		// ==================== XÓA COMBO ====================
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> DeleteCombo(int id)
		{
			var combo = await _context.Combos.FindAsync(id);
			if (combo != null)
			{
				var isUsed = await _context.BookingCombos.AnyAsync(bc => bc.ComboId == id);
				if (isUsed)
				{
					TempData["Error"] = "Không thể xóa combo vì đã có đơn hàng sử dụng!";
					return RedirectToAction(nameof(ComboList));
				}

				if (!string.IsNullOrEmpty(combo.ImageUrl) &&
					!combo.ImageUrl.Contains("placeholder") &&
					!combo.ImageUrl.Contains("default"))
				{
					string imagePath = Path.Combine(_webHostEnvironment.WebRootPath,
						combo.ImageUrl.TrimStart('/'));
					if (System.IO.File.Exists(imagePath))
					{
						System.IO.File.Delete(imagePath);
					}
				}

				_context.Combos.Remove(combo);
				await _context.SaveChangesAsync();
				TempData["Success"] = "Xóa combo thành công!";
			}
			return RedirectToAction(nameof(ComboList));
		}

		// ==================== API CHO KHÁCH HÀNG ====================
		
		[HttpGet]
		public async Task<IActionResult> GetCombos()
		{
			var combos = await _context.Combos
				.Where(c => c.IsActive)
				.Select(c => new {
					c.ComboId,
					c.ComboName,
					c.Price,
					c.Description,
					c.ImageUrl
				})
				.ToListAsync();
			return Json(combos);
		}
	}
}