namespace CRMLight.Core.Constants;

/// <summary>
/// Timing constants for Google Drive backup operations
/// </summary>
public static class DriveConstants
{
    /// <summary>
    /// Minimum interval between upload attempts to prevent API rate limiting
    /// Google Drive API has rate limits; spacing uploads helps prevent 429 errors
    /// </summary>
    public static readonly TimeSpan MinUploadInterval = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Debounce period for database change batching
    /// Waits this long after last change before triggering upload
    /// Longer delay reduces API calls when multiple changes happen in quick succession
    /// </summary>
    public static readonly TimeSpan ChangeDebounceDelay = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Startup delay before checking for remote database updates
    /// Allows app to fully initialize before attempting cloud sync
    /// </summary>
    public static readonly TimeSpan StartupCheckDelay = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Timeout for database file lock when attempting reset
    /// Prevents infinite wait if file is locked by another process
    /// </summary>
    public static readonly TimeSpan DatabaseLockTimeout = TimeSpan.FromMilliseconds(100);
}
