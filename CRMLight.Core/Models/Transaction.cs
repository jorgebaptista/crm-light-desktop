using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models;

/// <summary>
/// Represents a single financial transaction (income or expense).
/// This is the source of truth for all financial movements in the system.
/// </summary>
public class Transaction
{
    [Key]
    public int ID { get; set; }

    /// <summary>
    /// Date when the transaction occurred (not when it was recorded).
    /// </summary>
    [Required]
    public DateTime TransactionDate { get; set; }

    /// <summary>
    /// Type/category of the transaction.
    /// </summary>
    [Required]
    public TransactionType Type { get; set; }

    /// <summary>
    /// User-friendly description of the transaction.
    /// </summary>
    [Required]
    [MaxLength(512)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Income amount in cents (0 if this is an expense transaction).
    /// </summary>
    public int IncomeCents { get; set; }

    /// <summary>
    /// Expense amount in cents (0 if this is an income transaction).
    /// </summary>
    public int ExpenseCents { get; set; }

    /// <summary>
    /// Net amount: IncomeCents - ExpenseCents (positive = income, negative = expense).
    /// </summary>
    [NotMapped]
    public int NetAmountCents => IncomeCents - ExpenseCents;

    // ==================== Source Entity Links ====================
    // One of these may be populated to link back to the originating record

    /// <summary>
    /// Link to Receipt if this transaction originated from a receipt.
    /// </summary>
    public int? ReceiptId { get; set; }

    [ForeignKey(nameof(ReceiptId))]
    public Receipt? Receipt { get; set; }

    /// <summary>
    /// Link to EventoLancamento if this transaction originated from an event movement.
    /// </summary>
    public int? EventoLancamentoId { get; set; }

    [ForeignKey(nameof(EventoLancamentoId))]
    public EventoLancamento? EventoLancamento { get; set; }

    /// <summary>
    /// Link to EquipmentSale if this transaction originated from an equipment sale.
    /// </summary>
    public int? EquipmentSaleId { get; set; }

    [ForeignKey(nameof(EquipmentSaleId))]
    public EquipmentSale? EquipmentSale { get; set; }

    /// <summary>
    /// Link to Evento for event-related transactions (payments, general event income/expense).
    /// </summary>
    public int? EventoId { get; set; }

    [ForeignKey(nameof(EventoId))]
    public Evento? Evento { get; set; }

    // ==================== Actor Information ====================

    /// <summary>
    /// NEW: Person involved in this transaction (payer or recipient).
    /// This replaces SocioId and ClienteId.
    /// </summary>
    public int? PersonId { get; set; }

    [ForeignKey(nameof(PersonId))]
    public Person? Person { get; set; }

    /// <summary>
    /// LEGACY: Socio involved in this transaction (payer or recipient).
    /// Deprecated - use PersonId instead.
    /// </summary>
    public int? SocioId { get; set; }

    [ForeignKey(nameof(SocioId))]
    public Socio? Socio { get; set; }

    /// <summary>
    /// LEGACY: Cliente involved in this transaction (payer or recipient).
    /// Deprecated - use PersonId instead.
    /// </summary>
    public int? ClienteId { get; set; }

    [ForeignKey(nameof(ClienteId))]
    public Cliente? Cliente { get; set; }

    // ==================== Metadata ====================

    /// <summary>
    /// Additional notes or details about the transaction.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Payment method used (e.g., "Cash", "MBWay", "Bank Transfer", "Card").
    /// </summary>
    [MaxLength(64)]
    public string? PaymentMethod { get; set; }

    /// <summary>
    /// External reference number (e.g., bank transaction ID, invoice number).
    /// </summary>
    [MaxLength(128)]
    public string? ExternalReference { get; set; }

    /// <summary>
    /// Indicates if this is a projected/estimated transaction (not yet confirmed).
    /// For bank reconciliation, only non-projected transactions should match bank statements.
    /// </summary>
    public bool IsProjected { get; set; }

    /// <summary>
    /// Indicates if this transaction has been voided/cancelled.
    /// Voided transactions should not appear in balance calculations.
    /// </summary>
    public bool IsVoided { get; set; }

    /// <summary>
    /// Reason for voiding this transaction (e.g., "Participant cancelled").
    /// </summary>
    public string? VoidedReason { get; set; }

    /// <summary>
    /// When this transaction was voided.
    /// </summary>
    public DateTime? VoidedAt { get; set; }

    /// <summary>
    /// When this transaction record was created in the system.
    /// </summary>
    [Required]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this transaction record was last modified.
    /// </summary>
    public DateTime? ModifiedUtc { get; set; }

    /// <summary>
    /// User who created this transaction record (optional, for future multi-user support).
    /// </summary>
    [MaxLength(128)]
    public string? CreatedBy { get; set; }

    /// <summary>
    /// User who last modified this transaction record (optional).
    /// </summary>
    [MaxLength(128)]
    public string? ModifiedBy { get; set; }

    // ==================== Navigation Properties ====================

    /// <summary>
    /// Attachments linked to this transaction (receipts, invoices, proofs of payment).
    /// </summary>
    public List<TransactionAttachment> Attachments { get; set; } = [];
}
