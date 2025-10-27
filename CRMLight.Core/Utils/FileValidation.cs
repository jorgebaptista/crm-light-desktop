namespace CRMLight.Core.Utils;

/// <summary>
/// Provides file validation utilities for upload operations
/// </summary>
public static class FileValidation
{
    /// <summary>
    /// Maximum allowed file size in bytes (10 MB)
    /// </summary>
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Validates if a file size is within acceptable limits
    /// </summary>
    /// <param name="fileSize">File size in bytes</param>
    /// <returns>True if file size is valid, false otherwise</returns>
    public static bool IsFileSizeValid(long fileSize) => fileSize <= MaxFileSizeBytes;

    /// <summary>
    /// Formats a file size in bytes to a human-readable string (B, KB, MB, GB)
    /// </summary>
    /// <param name="bytes">File size in bytes</param>
    /// <returns>Formatted file size string (e.g., "5.23 MB")</returns>
    public static string FormatFileSize(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        double len = bytes;
        int order = 0;

        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }

        return $"{len:0.##} {sizes[order]}";
    }
}
