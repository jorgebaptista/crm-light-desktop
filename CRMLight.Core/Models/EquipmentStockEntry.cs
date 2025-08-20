using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models
{
    public class EquipmentStockEntry
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey("Item")]
        public int ItemId { get; set; }
        public EquipmentItem Item { get; set; } = null!;

        // Positive to add stock, negative to reduce
        public int QuantityChange { get; set; }

        public DateTime When { get; set; } = DateTime.UtcNow;

        public string? Notes { get; set; }
    }
}

