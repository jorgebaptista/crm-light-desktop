using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models;

public class ReceiptAudit
{
    [Key]
    public int ID { get; set; }

    [Required]
    public int ReceiptId { get; set; }

    [ForeignKey(nameof(ReceiptId))]
    public Receipt? Receipt { get; set; }

    [Required]
    [MaxLength(64)]
    public string Action { get; set; } = string.Empty; // e.g., Regenerated, Voided

    [MaxLength(1024)]
    public string? Details { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

