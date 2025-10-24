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
        System.Diagnostics.Debug.WriteLine("DATABASE INIT: Starting initialization...");
        
        // Always call EnsureCreated - it's idempotent and will only create if needed
        // This handles the 0KB file case where HasSchema might fail
        System.Diagnostics.Debug.WriteLine("DATABASE INIT: Calling EnsureCreated...");
        var created = dbContext.Database.EnsureCreated();
        System.Diagnostics.Debug.WriteLine($"DATABASE INIT: EnsureCreated returned: {created} (true = created, false = already existed)");
        
        // Verify schema was created
        if (!HasSchema(dbContext))
        {
            System.Diagnostics.Debug.WriteLine("DATABASE INIT ERROR: Schema check failed after EnsureCreated!");
            throw new InvalidOperationException("Failed to create database schema");
        }
        
        System.Diagnostics.Debug.WriteLine("DATABASE INIT: Schema verified successfully");

        // Enable WAL mode for better concurrency
        dbContext.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        System.Diagnostics.Debug.WriteLine("DATABASE INIT: WAL mode enabled");
    }

    /// <summary>
    /// Checks if the database has any user-created tables.
    /// Returns false for empty databases (0KB files or newly created).
    /// </summary>
    private static bool HasSchema(AppDbContext dbContext)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("DATABASE INIT: Checking if schema exists...");
            dbContext.Database.OpenConnection();
            using var cmd = dbContext.Database.GetDbConnection().CreateCommand();

            // Query sqlite_master for any user tables (excluding SQLite internal tables)
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' LIMIT 1";
            var result = cmd.ExecuteScalar();

            var hasSchema = result is not null && result != DBNull.Value;
            System.Diagnostics.Debug.WriteLine($"DATABASE INIT: Schema check result: {hasSchema} (found table: {result})");
            return hasSchema;
        }
        catch (Exception ex)
        {
            // If we can't check, assume no schema and let EnsureCreated handle it
            System.Diagnostics.Debug.WriteLine($"DATABASE INIT: Error checking schema (will assume no schema): {ex.Message}");
            return false;
        }
        finally
        {
            try { dbContext.Database.CloseConnection(); } catch { }
        }
    }
}
