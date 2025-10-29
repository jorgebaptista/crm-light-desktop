namespace CRMLight.Core.Models;

/// <summary>
/// Represents the membership status of a person in the system.
/// </summary>
public enum PersonStatus
{
    /// <summary>
    /// Non-member (never paid quotas or currently inactive).
    /// Can participate in events at cliente pricing.
    /// </summary>
    Cliente = 0,

    /// <summary>
    /// Active paying member with valid quota.
    /// Gets member pricing and full privileges.
    /// </summary>
    Socio = 1,

    /// <summary>
    /// Former socio whose quota expired and was not renewed.
    /// Downgraded automatically or manually.
    /// Can be shown in "recently expired" lists.
    /// Retains historical membership data.
    /// </summary>
    Inactive = 2
}
