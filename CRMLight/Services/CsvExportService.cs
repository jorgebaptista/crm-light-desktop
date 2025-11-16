using CRMLight.Core.Utils;
using CRMLight.Services.Env;
using Microsoft.Extensions.Logging;
using System.Text;

namespace CRMLight.Services;

/// <summary>
/// Centralized service for CSV export operations.
/// Handles file writing, directory creation, and error handling for CSV exports.
/// </summary>
public class CsvExportService
{
    private readonly PathRules _pathRules;
    private readonly ILogger<CsvExportService> _logger;

    public CsvExportService(PathRules pathRules, ILogger<CsvExportService> logger)
    {
        _pathRules = pathRules;
        _logger = logger;
    }

    /// <summary>
    /// Exports data to a CSV file and returns the file path.
    /// </summary>
    /// <param name="csvContent">Complete CSV document content</param>
    /// <param name="baseFileName">Base filename (without extension or timestamp)</param>
    /// <param name="itemCount">Number of items exported (for logging)</param>
    /// <param name="entityType">Type of entity being exported (for logging)</param>
    /// <returns>Full path to the created CSV file</returns>
    /// <exception cref="InvalidOperationException">If file write fails</exception>
    public async Task<string> ExportToCsvAsync(string csvContent, string baseFileName, int itemCount, string entityType)
    {
        var fileName = CsvExportHelper.SanitizeCsvFileName($"{baseFileName}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        var exportDir = _pathRules.GetExportsDir();

        Directory.CreateDirectory(exportDir);

        var filePath = Path.Combine(exportDir, fileName);

        try
        {
            await File.WriteAllTextAsync(filePath, csvContent, Encoding.UTF8);
            _logger.LogInformation("Exported {Count} {EntityType} to {FilePath}", itemCount, entityType, filePath);
            return filePath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export {EntityType} CSV to {FilePath}", entityType, filePath);
            throw new InvalidOperationException($"Failed to write CSV file: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Opens the export directory in the system file explorer.
    /// Fails silently if the operation is not supported or encounters an error.
    /// </summary>
    /// <param name="filePath">Optional: specific file path to highlight (currently opens parent directory)</param>
    public void OpenExportDirectory(string? filePath = null)
    {
        try
        {
            var directory = filePath != null ? Path.GetDirectoryName(filePath) : _pathRules.GetExportsDir();
            if (directory == null) return;

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = directory,
                UseShellExecute = true
            });
        }
        catch
        {
            // Swallow: opening the folder is a convenience only.
            // Platform might not support this operation.
        }
    }

    /// <summary>
    /// Builds a CSV document from rows (convenience method wrapping CsvExportHelper).
    /// </summary>
    /// <param name="rows">Collection of CSV rows (header + data)</param>
    /// <returns>Complete CSV document as string</returns>
    public string BuildCsvDocument(IEnumerable<string> rows)
        => CsvExportHelper.BuildCsvDocument(rows);
}
