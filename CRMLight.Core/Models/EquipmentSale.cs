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

        // Buyer links (one of them may be set)
        
        /// <summary>
        /// NEW: Person who purchased this equipment.
        /// This replaces SocioId and ClienteId.
        /// </summary>
        public int? PersonId { get; set; }
        public Person? Person { get; set; }

        /// <summary>
        /// LEGACY: Socio who purchased this equipment.
        /// Deprecated - use PersonId instead.
        /// </summary>
        public int? SocioId { get; set; }
        public Socio? Socio { get; set; }

        /// <summary>
        /// LEGACY: Cliente who purchased this equipment.
        /// Deprecated - use PersonId instead.
        /// </summary>
        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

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