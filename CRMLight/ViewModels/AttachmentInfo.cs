using CRMLight.Core.Models;

namespace CRMLight.ViewModels;

/// <summary>
/// Unified view model representing any attachment in the system (receipts, invoices, documents).
/// </summary>
public record AttachmentInfo
{
    public int Id { get; init; }
    public AttachmentType Type { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string FilePath { get; init; } = string.Empty;
    public string? DriveFileId { get; init; }
    public DateTime Date { get; init; }
    public long? FileSizeBytes { get; init; }
    public string? Description { get; init; }
    public string? ContentType { get; init; }
    
    // Entity relationship information
    public EntityReference? RelatedEntity { get; init; }
    
    // Receipt-specific fields
    public string? ReceiptNumber { get; init; }
    public int? AmountCents { get; init; }
    public string? PersonName { get; init; }
    public bool IsVoided { get; init; }
}

/// <summary>
/// Reference to the entity this attachment is related to.
/// </summary>
public record EntityReference
{
    public EntityType Type { get; init; }
    public int Id { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string? SecondaryInfo { get; init; } // e.g., "Stock Entry #123" or "Transaction #456"
}

/// <summary>
/// Type of entity an attachment can be related to.
/// </summary>
public enum EntityType
{
    Person,
    Equipment,
    Transaction,
    Event,
    StockEntry
}
