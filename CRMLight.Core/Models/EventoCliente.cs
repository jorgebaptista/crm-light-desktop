using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models
{
    public class EventoCliente
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Evento")]
        public int EventoId { get; set; }

        public Evento Evento { get; set; } = null!;

        [ForeignKey("Cliente")]
        public int ClienteId { get; set; }

        public Cliente Cliente { get; set; } = null!;

        /// <summary>
        /// Optional receipt generated for this participant addition
        /// </summary>
        public int? ReceiptId { get; set; }

        [ForeignKey("ReceiptId")]
        public Receipt? Receipt { get; set; }

        /// <summary>
        /// Transaction record for this participant's payment (EventIncome)
        /// </summary>
        public int? TransactionId { get; set; }

        /// <summary>
        /// Whether this participant entry has been voided
        /// </summary>
        public bool IsVoided { get; set; }

        /// <summary>
        /// Reason for voiding this participant (e.g., "Cancelled registration")
        /// </summary>
        public string? VoidedReason { get; set; }

        /// <summary>
        /// When this participant was voided
        /// </summary>
        public DateTime? VoidedAt { get; set; }

        /// <summary>
        /// When this participant was added to the event
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}