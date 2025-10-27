namespace CRMLight.Core.Constants;

/// <summary>
/// Default pagination configuration for data grids and tables
/// </summary>
public static class PaginationDefaults
{
    /// <summary>
    /// Available options for rows per page in pagination controls
    /// </summary>
    public static readonly int[] RowsPerPageOptions = [10, 15, 25, 50];

    /// <summary>
    /// Default number of rows to display per page
    /// </summary>
    public const int DefaultRowsPerPage = 15;

    /// <summary>
    /// Maximum number of items to load in a single query (for safety)
    /// </summary>
    public const int MaxPageSize = 100;
}
