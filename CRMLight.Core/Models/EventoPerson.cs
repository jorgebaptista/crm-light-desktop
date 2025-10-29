using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models;

/// <summary>
/// Unified join table linking Persons to Eventos.
/// Replaces EventoSocio and EventoCliente with single relationship.
/// </summary>
public class EventoPerson
{
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// Foreign key to the Evento.
    /// </summary>
    [Required]
    public int EventoId { get; set; }

    /// <summary>
    /// Navigation property to the Evento.
    /// </summary>
    public Evento? Evento { get; set; }

    /// <summary>
    /// Foreign key to the Person participating in this event.
    /// </summary>
    [Required]
    public int PersonId { get; set; }

    /// <summary>
    /// Navigation property to the Person.
    /// </summary>
    public Person? Person { get; set; }

    /// <summary>
    /// Foreign key to the associated Transaction (event income record).
    /// </summary>
    public int? TransactionId { get; set; }

    /// <summary>
    /// Navigation property to the Transaction.
    /// </summary>
    public Transaction? Transaction { get; set; }

    /// <summary>
    /// Foreign key to the associated Receipt if one was generated.
    /// </summary>
    public int? ReceiptId { get; set; }

    /// <summary>
    /// Navigation property to the Receipt.
    /// </summary>
    public Receipt? Receipt { get; set; }

    /// <summary>
    /// Date/time when person was added to the event.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Whether this participant record has been voided (canceled).
    /// </summary>
    public bool IsVoided { get; set; }

    /// <summary>
    /// Reason why the participant was voided (if applicable).
    /// </summary>
    public string? VoidedReason { get; set; }

    /// <summary>
    /// Date/time when participant was voided (if applicable).
    /// </summary>
    public DateTime? VoidedAt { get; set; }
}
