using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models
{
    public class EquipmentSale
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey("Item")]
        public int ItemId { get; set; }

        public EquipmentItem Item { get; set; } = null!;

        [Required]
        public int Quantity { get; set; }

        // Unit price in cents used in this sale
        [Required]
        public int UnitPriceCents { get; set; }

        public DateTime When { get; set; } = DateTime.UtcNow;

        public string? Notes { get; set; }

        // Buyer link
        
        /// <summary>
        /// Person who purchased this equipment.
        /// </summary>
        public int? PersonId { get; set; }
        public Person? Person { get; set; }

        public int? EventoId { get; set; }
        public Evento? Evento { get; set; }

        // Voiding support
        public bool IsVoided { get; set; }
        public string? VoidedReason { get; set; }
        public DateTime? VoidedAt { get; set; }

        // Link to the transaction record
        public int? TransactionId { get; set; }
        public Transaction? Transaction { get; set; }

        // Receipt support (optional - for tracking if a receipt was generated)
        public int? ReceiptId { get; set; }
        public Receipt? Receipt { get; set; }
    }
}