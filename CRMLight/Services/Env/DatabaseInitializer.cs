using CRMLight.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Services.Env;

/// <summary>
/// Handles first-time database creation and validation.
/// Ensures database schema is created even when empty placeholder files exist.
/// </summary>
public static class DatabaseInitializer
{
    /// <summary>
    /// Initializes the database, creating schema if needed and applying upgrades.
    /// Handles edge case where Google Drive or other sync creates empty 0KB database files.
    /// </summary>
    public static void Initialize(AppDbContext dbContext)
    {
        // Check if database has any user tables (handles 0KB empty file case)
        if (!HasSchema(dbContext))
        {
            // Database file exists but has no schema - create it
            dbContext.Database.EnsureCreated();
        }

        // Apply any additive schema changes for existing databases
        // Temporarily disabled during development - just delete and recreate DB instead
        // SchemaUpgrader.Run(dbContext);

        // Enable WAL mode for better concurrency
        dbContext.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
    }

    /// <summary>
    /// Checks if the database has any user-created tables.
    /// Returns false for empty databases (0KB files or newly created).
    /// </summary>
    private static bool HasSchema(AppDbContext dbContext)
    {
        try
        {
            dbContext.Database.OpenConnection();
            using var cmd = dbContext.Database.GetDbConnection().CreateCommand();

            // Query sqlite_master for any user tables (excluding SQLite internal tables)
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' LIMIT 1";
            var result = cmd.ExecuteScalar();

            return result is not null && result != DBNull.Value;
        }
        catch
        {
            // If we can't check, assume no schema and let EnsureCreated handle it
            return false;
        }
        finally
        {
            try { dbContext.Database.CloseConnection(); } catch { }
        }
    }
}
