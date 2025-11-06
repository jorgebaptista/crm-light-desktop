using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models
{
    public class EventoLancamento
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey("Evento")]
        public int EventoId { get; set; }

        public Evento Evento { get; set; } = null!;

        // Date of the movement (defaults to today)
        public DateTime DataLancamento { get; set; } = DateTime.Today;

        [Required]
        public string Nome { get; set; } = string.Empty;

        public string? Detalhes { get; set; }

        // Monetary values in cents
        public int Receita { get; set; }

        public int Despesa { get; set; }

        // Voiding support
        public bool IsVoided { get; set; }

        public string? VoidedReason { get; set; }
        public DateTime? VoidedAt { get; set; }

        // Link to the primary transaction record (for balance integration)
        // Note: An EventoLancamento may create multiple transactions (income + expense),
        // but we store the primary one for quick reference
        public int? TransactionId { get; set; }

        // Receipt support (optional - for revenue movements with generated receipts)
        public int? ReceiptId { get; set; }

        [ForeignKey(nameof(ReceiptId))]
        public Receipt? Receipt { get; set; }

        public int? ReceiptPersonId { get; set; }

        [ForeignKey(nameof(ReceiptPersonId))]
        public Person? ReceiptPerson { get; set; }
    }
}
