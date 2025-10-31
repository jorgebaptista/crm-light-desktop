using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models;

/// <summary>
/// Represents the opening balance for a fiscal year.
/// This is the balance carried forward from the previous year.
/// </summary>
public class OpeningBalance
{
    [Key]
    public int ID { get; set; }

    /// <summary>
    /// The fiscal year this opening balance applies to.
    /// </summary>
    [Required]
    public int Year { get; set; }

    /// <summary>
    /// Opening balance amount in cents (can be negative).
    /// This is the ending balance from the previous year.
    /// </summary>
    [Required]
    public int BalanceCents { get; set; }

    /// <summary>
    /// Notes about this opening balance (e.g., "Verified against bank statement", "Manual entry").
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// When this opening balance was recorded.
    /// </summary>
    [Required]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Who recorded this opening balance (for audit trail).
    /// </summary>
    [MaxLength(128)]
    public string? CreatedBy { get; set; }

    /// <summary>
    /// Last modification timestamp.
    /// </summary>
    public DateTime? ModifiedUtc { get; set; }

    /// <summary>
    /// Whether this opening balance has been verified/confirmed.
    /// </summary>
    public bool IsVerified { get; set; }
}
