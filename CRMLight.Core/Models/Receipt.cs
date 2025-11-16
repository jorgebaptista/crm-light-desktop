using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models;

public class Receipt
{
    [Key]
    public int ID { get; set; }

    /// <summary>
    /// Person who this receipt is issued to.
    /// </summary>
    public int? PersonId { get; set; }

    [ForeignKey(nameof(PersonId))]
    public Person? Person { get; set; }

    [Required]
    [MaxLength(32)]
    public string Number { get; set; } = string.Empty; // e.g., 2025-0001

    public DateTime IssueDate { get; set; }

    [Required]
    public int AmountCents { get; set; }

    [MaxLength(256)]
    public string? Reference { get; set; }

    [MaxLength(128)]
    public string Place { get; set; } = string.Empty;

    /// <summary>
    /// Reference to the generated PDF file stored in the unified Attachment table.
    /// </summary>
    public int? AttachmentId { get; set; }

    [ForeignKey(nameof(AttachmentId))]
    public Attachment? Attachment { get; set; }

    // Soft-void flag to cancel/void a receipt without deleting the record
    public bool IsVoided { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}