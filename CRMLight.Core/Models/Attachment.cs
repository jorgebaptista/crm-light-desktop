using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models;

/// <summary>
/// Unified model for all file attachments in the system.
/// Replaces inline file storage in Receipt, EquipmentStockEntry, and separate TransactionAttachment table.
/// </summary>
public class Attachment
{
    [Key]
    public int ID { get; set; }

    /// <summary>
    /// Type/category of this attachment.
    /// </summary>
    [Required]
    public AttachmentType Type { get; set; }

    /// <summary>
    /// Original filename of the attachment.
    /// </summary>
    [Required]
    [MaxLength(256)]
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Local file path where the attachment is stored.
    /// </summary>
    [Required]
    [MaxLength(512)]
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Google Drive file ID if the attachment is backed up to Drive.
    /// </summary>
    [MaxLength(128)]
    public string? DriveFileId { get; set; }

    /// <summary>
    /// MD5 checksum of the file for integrity verification.
    /// </summary>
    [MaxLength(64)]
    public string? Md5 { get; set; }

    /// <summary>
    /// MIME type of the file (e.g., "application/pdf", "image/jpeg").
    /// </summary>
    [MaxLength(128)]
    public string ContentType { get; set; } = "application/octet-stream";

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long FileSizeBytes { get; set; }

    /// <summary>
    /// Optional description of what this attachment contains.
    /// </summary>
    [MaxLength(512)]
    public string? Description { get; set; }

    /// <summary>
    /// When this attachment was uploaded/created.
    /// </summary>
    [Required]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    // ==================== Foreign Keys for Different Entity Types ====================
    // Only one of these should be set depending on what the attachment is linked to

    /// <summary>
    /// If this is a receipt PDF, link to the Receipt record.
    /// </summary>
    public int? ReceiptId { get; set; }

    [ForeignKey(nameof(ReceiptId))]
    public Receipt? Receipt { get; set; }

    /// <summary>
    /// If this is a transaction document, link to the Transaction.
    /// </summary>
    public int? TransactionId { get; set; }

    [ForeignKey(nameof(TransactionId))]
    public Transaction? Transaction { get; set; }

    /// <summary>
    /// If this is a stock invoice, link to the EquipmentStockEntry.
    /// </summary>
    public int? StockEntryId { get; set; }

    [ForeignKey(nameof(StockEntryId))]
    public EquipmentStockEntry? StockEntry { get; set; }

    /// <summary>
    /// If this is an event document, link to the Evento.
    /// </summary>
    public int? EventoId { get; set; }

    [ForeignKey(nameof(EventoId))]
    public Evento? Evento { get; set; }
}

/// <summary>
/// Type/category of attachment in the system.
/// </summary>
public enum AttachmentType
{
    /// <summary>System-generated receipt PDF</summary>
    Receipt = 0,
    
    /// <summary>User-uploaded invoice for stock purchases</summary>
    StockInvoice = 1,
    
    /// <summary>User-uploaded document for transactions (proof of payment, invoice, etc.)</summary>
    TransactionDocument = 2,
    
    /// <summary>User-uploaded document for events</summary>
    EventDocument = 3,
    
    /// <summary>Generic document or photo</summary>
    Other = 99
}
