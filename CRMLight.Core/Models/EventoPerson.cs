using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models;

/// <summary>
/// Unified join table linking Persons to Eventos.
/// Replaces EventoSocio and EventoCliente with single relationship.
/// </summary>
public class EventoPerson
{
    [Key]
    public int ID { get; set; }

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
    /// Status of the person at the time they joined the event.
    /// Preserved for historical accuracy even if their status changes later.
    /// </summary>
    [Required]
    public PersonStatus StatusAtJoin { get; set; }

    /// <summary>
    /// Date/time when person was added to the event.
    /// </summary>
    public DateTime AddedUtc { get; set; } = DateTime.UtcNow;
}
