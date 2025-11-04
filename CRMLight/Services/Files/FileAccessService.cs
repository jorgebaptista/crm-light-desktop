using Microsoft.Extensions.Logging;

namespace CRMLight.Services.Files;

/// <summary>
/// Provides unified file access functionality for receipts, attachments, and other documents.
/// Handles opening files from Google Drive with local file fallback.
/// </summary>
public class FileAccessService
{
    private readonly ILogger<FileAccessService>? _logger;

    public FileAccessService(ILogger<FileAccessService>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Checks if a file exists locally.
    /// </summary>
    public static bool CanOpenLocalFile(string? filePath)
        => !string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath);

    /// <summary>
    /// Checks if a file has a Google Drive file ID.
    /// </summary>
    public static bool CanOpenInDrive(string? driveFileId)
        => !string.IsNullOrWhiteSpace(driveFileId);

    /// <summary>
    /// Opens a file in Google Drive with fallback to local file.
    /// Tries Drive first if available, then falls back to local file.
    /// </summary>
    /// <param name="filePath">Local file path (optional if Drive ID is provided)</param>
    /// <param name="driveFileId">Google Drive file ID (optional if local file exists)</param>
    /// <param name="fileDescription">Description for logging (e.g., "Receipt #123", "Stock Invoice")</param>
    /// <exception cref="FileNotFoundException">Thrown if file is not accessible via Drive or locally</exception>
    public async Task OpenFileAsync(string? filePath, string? driveFileId, string? fileDescription = null)
    {
        var description = fileDescription ?? "File";

        // Try to open from Google Drive first if available
        if (CanOpenInDrive(driveFileId))
        {
            try
            {
                var url = $"https://drive.google.com/file/d/{driveFileId}/view";
                _logger?.LogInformation("Opening {Description} in Google Drive: {DriveFileId}", description, driveFileId);
                await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(url);
                return;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to open {Description} in Drive (ID: {DriveFileId}), falling back to local file", 
                    description, driveFileId);
                // Fall through to local file fallback
            }
        }

        // Fallback: Open local file if it exists
        if (CanOpenLocalFile(filePath))
        {
            try
            {
                _logger?.LogInformation("Opening {Description} from local file: {FilePath}", description, filePath);
                await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(new Microsoft.Maui.ApplicationModel.OpenFileRequest
                {
                    File = new Microsoft.Maui.Storage.ReadOnlyFile(filePath!)
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to open {Description} from local file: {FilePath}", description, filePath);
                throw;
            }
        }
        else
        {
            _logger?.LogWarning("Cannot open {Description}: no Drive file ID and local file not found at {FilePath}", 
                description, filePath ?? "(null)");
            throw new FileNotFoundException($"File not found: {filePath}");
        }
    }

    /// <summary>
    /// Opens a file from local storage only.
    /// </summary>
    /// <param name="filePath">Local file path</param>
    /// <param name="fileDescription">Description for logging</param>
    /// <exception cref="FileNotFoundException">Thrown if file doesn't exist locally</exception>
    public async Task OpenLocalFileAsync(string filePath, string? fileDescription = null)
    {
        if (!CanOpenLocalFile(filePath))
        {
            var description = fileDescription ?? "File";
            _logger?.LogWarning("Cannot open {Description}: file not found at {FilePath}", description, filePath);
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        try
        {
            _logger?.LogInformation("Opening {Description} from local file: {FilePath}", fileDescription ?? "File", filePath);
            await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(new Microsoft.Maui.ApplicationModel.OpenFileRequest
            {
                File = new Microsoft.Maui.Storage.ReadOnlyFile(filePath)
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to open file from local path: {FilePath}", filePath);
            throw;
        }
    }

    /// <summary>
    /// Opens a file in Google Drive only (no local fallback).
    /// </summary>
    /// <param name="driveFileId">Google Drive file ID</param>
    /// <param name="fileDescription">Description for logging</param>
    /// <exception cref="ArgumentException">Thrown if Drive file ID is null or empty</exception>
    public async Task OpenInDriveAsync(string driveFileId, string? fileDescription = null)
    {
        if (!CanOpenInDrive(driveFileId))
        {
            throw new ArgumentException("Drive file ID is required", nameof(driveFileId));
        }

        try
        {
            var url = $"https://drive.google.com/file/d/{driveFileId}/view";
            _logger?.LogInformation("Opening {Description} in Google Drive: {DriveFileId}", fileDescription ?? "File", driveFileId);
            await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(url);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to open file in Google Drive: {DriveFileId}", driveFileId);
            throw;
        }
    }
}
