using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace nafCine.Models
{
    public class BookingCombo
    {
        [Key]
        public int BookingComboId { get; set; }

        public int BookingId { get; set; }

        public int ComboId { get; set; }

        [Required]
        public int Quantity { get; set; } = 1;

        [Column(TypeName = "decimal(10,2)")]
        public decimal UnitPrice { get; set; }

        // Navigation properties
        [ForeignKey("BookingId")]
        public virtual Booking? Booking { get; set; }

        [ForeignKey("ComboId")]
        public virtual Combo? Combo { get; set; }
    }
}