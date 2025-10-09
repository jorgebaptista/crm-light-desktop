using CRMLight.Core.Models;

namespace CRMLight.Core.Utils;

/// <summary>
/// Extension methods and utilities for TipoQuota enum.
/// Provides display names, month calculations, and common operations for quota types.
/// </summary>
public static class QuotaTypeExtensions
{
    /// <summary>
    /// Gets the resource key for localization of a quota type.
    /// Use with IStringLocalizer to get the localized display name.
    /// </summary>
    /// <param name="quotaType">The quota type to get the resource key for</param>
    /// <returns>Resource key for localization (Semestral, Annual, or Bianual)</returns>
    public static string GetResourceKey(this TipoQuota quotaType)
    {
        return quotaType switch
        {
            TipoQuota.Semestral => "Semestral",
            TipoQuota.Anual => "Annual",
            TipoQuota.Bianual => "Bianual",
            _ => quotaType.ToString()
        };
    }

    /// <summary>
    /// Gets the number of months for a quota type period.
    /// </summary>
    /// <param name="quotaType">The quota type</param>
    /// <returns>Number of months (6 for Semestral, 12 for Anual, 24 for Bianual)</returns>
    public static int GetMonths(this TipoQuota quotaType)
    {
        return quotaType switch
        {
            TipoQuota.Semestral => 6,
            TipoQuota.Anual => 12,
            TipoQuota.Bianual => 24,
            _ => 6
        };
    }

    /// <summary>
    /// Attempts to detect the quota type from a reference string.
    /// </summary>
    /// <param name="reference">The reference string to analyze</param>
    /// <returns>Detected quota type, or null if cannot be determined</returns>
    public static TipoQuota? DetectFromReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference)) return null;

        var normalized = reference.Trim().ToLowerInvariant();
        if (normalized.Contains("bianual")) return TipoQuota.Bianual;
        if (normalized.Contains("anual")) return TipoQuota.Anual;
        if (normalized.Contains("semestral")) return TipoQuota.Semestral;

        return null;
    }
}
