namespace CRMLight.Core.Interfaces;

/// <summary>
/// Interface for entities that support soft delete.
/// Soft-deleted records are marked with a timestamp instead of being permanently removed from the database.
/// </summary>
public interface ISoftDeletable
{
    /// <summary>
    /// Timestamp when this record was soft-deleted (null = not deleted).
    /// </summary>
    DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Username or identifier of who deleted this record.
    /// </summary>
    string? DeletedBy { get; set; }
}
