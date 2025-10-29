using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models;

public class Receipt
{
    [Key]
    public int ID { get; set; }

    /// <summary>
    /// NEW: Person who this receipt is issued to.
    /// This replaces SocioId.
    /// </summary>
    public int? PersonId { get; set; }

    [ForeignKey(nameof(PersonId))]
    public Person? Person { get; set; }

    /// <summary>
    /// LEGACY: Socio who this receipt is issued to.
    /// Deprecated - use PersonId instead.
    /// </summary>
    [Required]
    public int SocioId { get; set; }

    [ForeignKey(nameof(SocioId))]
    public Socio? Socio { get; set; }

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

    [Required]
    public string FilePath { get; set; } = string.Empty;

    public string? DriveFileId { get; set; }

    // Optional integrity checksum for the generated PDF (uppercase hex MD5)
    [MaxLength(64)]
    public string? Md5 { get; set; }

    // Soft-void flag to cancel/void a receipt without deleting the record
    public bool IsVoided { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
