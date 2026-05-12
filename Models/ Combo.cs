using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace nafCine.Models
{
    public class Combo
    {
        [Key]
        public int ComboId { get; set; }

        [Required(ErrorMessage = "Tên combo không được để trống")]
        [StringLength(100, ErrorMessage = "Tên combo không quá 100 ký tự")]
        [Display(Name = "Tên combo")]
        public string ComboName { get; set; } = null!;

        [StringLength(500, ErrorMessage = "Mô tả không quá 500 ký tự")]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Giá không được để trống")]
        [Range(0, 1000000, ErrorMessage = "Giá từ 0 đến 1.000.000")]
        [Column(TypeName = "decimal(10,2)")]
        [Display(Name = "Giá (VNĐ)")]
        public decimal Price { get; set; }

        [StringLength(500, ErrorMessage = "URL hình ảnh không quá 500 ký tự")]
        [Display(Name = "URL hình ảnh")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Đang bán")]
        public bool IsActive { get; set; } = true;
    }
}