using CRMLight.Core.Data;
using CRMLight.Services.Env;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services;

/// <summary>
/// Manages receipt number generation with configurable starting number
/// Checks both database and settings to prevent duplicate numbers across multiple PCs
/// </summary>
public class ReceiptNumberService(ClubProfileSettingsStore settingsStore, AppDbContext db, ILogger<ReceiptNumberService>? logger = null)
{
    private readonly ClubProfileSettingsStore _settingsStore = settingsStore;
    private readonly AppDbContext _db = db;
    private readonly ILogger<ReceiptNumberService>? _logger = logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>
    /// Gets and increments the next receipt number for the given year
    /// Thread-safe implementation that checks both database and settings to prevent duplicates across multiple PCs
    /// </summary>
    /// <param name="year">Receipt year for the prefix (e.g., 2025)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Formatted receipt number like "2025-0080"</returns>
    public async Task<string> GetNextReceiptNumberAsync(int year, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var settings = _settingsStore.Get();
            var settingsNumber = settings.NextReceiptNumber;

            // Check database for highest existing number for this year to prevent duplicates across PCs
            var prefix = $"{year}-";
            var lastForYear = await _db.Receipts
                .AsNoTracking()
                .Where(r => r.Number.StartsWith(prefix))
                .OrderByDescending(r => r.Number)
                .Select(r => r.Number)
                .FirstOrDefaultAsync(cancellationToken);

            int databaseMaxNumber = 0;
            if (!string.IsNullOrWhiteSpace(lastForYear) && lastForYear.Length > prefix.Length)
            {
                var part = lastForYear[prefix.Length..];
                if (int.TryParse(part, out var n))
                {
                    databaseMaxNumber = n;
                }
            }

            // Use the maximum of (database max + 1) or settings value to prevent duplicates
            var nextNumber = Math.Max(databaseMaxNumber + 1, settingsNumber);

            // Format: YYYY-NNNN (e.g., 2025-0080)
            var number = $"{year}-{nextNumber:0000}";

            // Save next number for this PC
            settings.NextReceiptNumber = nextNumber + 1;
            _settingsStore.Save(settings);

            if (nextNumber != settingsNumber)
            {
                _logger?.LogWarning("Receipt number adjusted from settings {Settings} to {Actual} to prevent duplicate (database max was {DbMax})",
                    settingsNumber, nextNumber, databaseMaxNumber);
            }

            _logger?.LogInformation("Generated receipt number {Number} (next will be {Next})", number, settings.NextReceiptNumber);

            return number;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Gets the current next receipt number without incrementing it
    /// Checks both database and settings to show accurate preview
    /// </summary>
    public async Task<int> GetCurrentNextNumberAsync(int year, CancellationToken cancellationToken = default)
    {
        var settings = _settingsStore.Get();
        var settingsNumber = settings.NextReceiptNumber;

        // Check database for highest existing number for this year
        var prefix = $"{year}-";
        var lastForYear = await _db.Receipts
            .AsNoTracking()
            .Where(r => r.Number.StartsWith(prefix))
            .OrderByDescending(r => r.Number)
            .Select(r => r.Number)
            .FirstOrDefaultAsync(cancellationToken);

        int databaseMaxNumber = 0;
        if (!string.IsNullOrWhiteSpace(lastForYear) && lastForYear.Length > prefix.Length)
        {
            var part = lastForYear[prefix.Length..];
            if (int.TryParse(part, out var n))
            {
                databaseMaxNumber = n;
            }
        }

        // Return the maximum to show what will actually be used
        return Math.Max(databaseMaxNumber + 1, settingsNumber);
    }

    /// <summary>
    /// Resets the receipt numbering to start from a specific number
    /// WARNING: This should only be used with extreme caution to avoid duplicate receipt numbers
    /// </summary>
    /// <param name="startingNumber">The number to start from (e.g., 80)</param>
    public async Task ResetReceiptNumberingAsync(int startingNumber)
    {
        await _lock.WaitAsync();
        try
        {
            var settings = _settingsStore.Get();
            var oldNumber = settings.NextReceiptNumber;
            settings.NextReceiptNumber = startingNumber;
            _settingsStore.Save(settings);

            _logger?.LogWarning("Receipt numbering reset from {OldNumber} to {NewNumber}", oldNumber, startingNumber);
        }
        finally
        {
            _lock.Release();
        }
    }
}
