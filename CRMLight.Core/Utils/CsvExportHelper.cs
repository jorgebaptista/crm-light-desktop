using System.Globalization;
using System.Text;

namespace CRMLight.Core.Utils;

/// <summary>
/// Helper class for CSV export functionality.
/// Provides methods for formatting and escaping CSV data.
/// </summary>
public static class CsvExportHelper
{
    /// <summary>
    /// Escapes a string value for CSV format by wrapping in quotes and escaping internal quotes.
    /// </summary>
    /// <param name="value">The value to escape</param>
    /// <returns>Escaped CSV-safe string</returns>
    public static string EscapeForCsv(string? value)
    {
        var sanitized = (value ?? string.Empty).Replace("\"", "\"\"");
        return $"\"{sanitized}\"";
    }

    /// <summary>
    /// Formats cents as euros in CSV format (e.g., 1234 cents becomes "12.34").
    /// </summary>
    /// <param name="cents">Amount in cents</param>
    /// <returns>Formatted decimal string with 2 decimal places</returns>
    public static string FormatCentsCsv(int cents)
        => (cents / 100.0m).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats nullable cents as euros in CSV format.
    /// Returns empty string if null.
    /// </summary>
    /// <param name="cents">Amount in cents (nullable)</param>
    /// <returns>Formatted decimal string or empty string if null</returns>
    public static string FormatNullableCentsCsv(int? cents)
        => cents.HasValue ? (cents.Value / 100.0m).ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>
    /// Formats a decimal as euros in CSV format.
    /// </summary>
    /// <param name="euros">Amount in euros</param>
    /// <returns>Formatted decimal string with 2 decimal places</returns>
    public static string FormatEurosCsv(decimal euros)
        => euros.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a nullable decimal as euros in CSV format.
    /// Returns empty string if null.
    /// </summary>
    /// <param name="euros">Amount in euros (nullable)</param>
    /// <returns>Formatted decimal string or empty string if null</returns>
    public static string FormatNullableEurosCsv(decimal? euros)
        => euros.HasValue ? euros.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>
    /// Formats a date in ISO 8601 format for CSV (yyyy-MM-dd).
    /// </summary>
    /// <param name="date">The date to format</param>
    /// <returns>Formatted date string</returns>
    public static string FormatDateCsv(DateTime date)
        => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a nullable date in ISO 8601 format for CSV.
    /// Returns empty string if null.
    /// </summary>
    /// <param name="date">The date to format (nullable)</param>
    /// <returns>Formatted date string or empty string if null</returns>
    public static string FormatNullableDateCsv(DateTime? date)
        => date.HasValue ? date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>
    /// Formats a DateTime in ISO 8601 with time format for CSV (yyyy-MM-dd HH:mm:ss).
    /// </summary>
    /// <param name="dateTime">The date/time to format</param>
    /// <returns>Formatted date/time string</returns>
    public static string FormatDateTimeCsv(DateTime dateTime)
        => dateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a nullable DateTime in ISO 8601 with time format for CSV.
    /// Returns empty string if null.
    /// </summary>
    /// <param name="dateTime">The date/time to format (nullable)</param>
    /// <returns>Formatted date/time string or empty string if null</returns>
    public static string FormatNullableDateTimeCsv(DateTime? dateTime)
        => dateTime.HasValue ? dateTime.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>
    /// Formats a boolean as "Yes" or "No" for CSV.
    /// </summary>
    /// <param name="value">The boolean value</param>
    /// <returns>"Yes" or "No"</returns>
    public static string FormatBooleanCsv(bool value)
        => value ? "Yes" : "No";

    /// <summary>
    /// Formats a nullable boolean as "Yes", "No", or empty string for CSV.
    /// </summary>
    /// <param name="value">The boolean value (nullable)</param>
    /// <returns>"Yes", "No", or empty string if null</returns>
    public static string FormatNullableBooleanCsv(bool? value)
        => value.HasValue ? (value.Value ? "Yes" : "No") : string.Empty;

    /// <summary>
    /// Creates a CSV header row from column names.
    /// </summary>
    /// <param name="columns">Array of column names</param>
    /// <returns>CSV header string</returns>
    public static string CreateHeaderRow(params string[] columns)
        => string.Join(',', columns.Select(EscapeForCsv));

    /// <summary>
    /// Creates a CSV data row from values.
    /// Values are automatically escaped.
    /// </summary>
    /// <param name="values">Array of values (will be converted to strings)</param>
    /// <returns>CSV data row string</returns>
    public static string CreateDataRow(params object?[] values)
        => string.Join(',', values.Select(v => EscapeForCsv(v?.ToString())));

    /// <summary>
    /// Builds a complete CSV document from rows.
    /// </summary>
    /// <param name="rows">Collection of CSV rows (already formatted)</param>
    /// <returns>Complete CSV document as string</returns>
    public static string BuildCsvDocument(IEnumerable<string> rows)
    {
        var builder = new StringBuilder();
        foreach (var row in rows)
        {
            builder.AppendLine(row);
        }
        return builder.ToString();
    }

    /// <summary>
    /// Validates and sanitizes a filename for CSV export.
    /// Removes invalid characters and ensures .csv extension.
    /// </summary>
    /// <param name="baseName">Base filename without extension</param>
    /// <returns>Sanitized filename with .csv extension</returns>
    public static string SanitizeCsvFileName(string baseName)
    {
        // Remove invalid filename characters
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", baseName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
        
        // Ensure it ends with .csv
        if (!sanitized.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            sanitized += ".csv";
        }
        
        return sanitized;
    }
}
