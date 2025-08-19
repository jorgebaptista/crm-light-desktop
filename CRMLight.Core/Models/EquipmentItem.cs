using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models
{
    public class EquipmentItem
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Sku { get; set; }

        // Prices in cents
        public int? DefaultPriceCents { get; set; }
        public int? PriceSocioCents { get; set; }
        public int? PriceClienteCents { get; set; }

        // Initial stock for the item (simple model)
        public int InitialStock { get; set; }

        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
