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

        /// <summary>
        /// Total cost of this stock movement (in cents). Zero for cost-free adjustments.
        /// </summary>
        public int CostCents { get; set; }

        /// <summary>
        /// Reason provided when an attachment/invoice was not supplied.
        /// </summary>
        public string? NoAttachmentReason { get; set; }

        // Voiding support
        public bool IsVoided { get; set; }

        public string? VoidedReason { get; set; }
        public DateTime? VoidedAt { get; set; }

        // Link to the transaction record (for balance integration)
        // Stock entries create expense transactions when purchasing inventory
        public int? TransactionId { get; set; }

        [ForeignKey(nameof(TransactionId))]
        public Transaction? Transaction { get; set; }

        /// <summary>
        /// Reference to invoice/receipt file stored in the unified Attachment table.
        /// </summary>
        public int? AttachmentId { get; set; }

        [ForeignKey(nameof(AttachmentId))]
        public Attachment? Attachment { get; set; }
    }
}
