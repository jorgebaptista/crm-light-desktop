using CRMLight.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services.Env;

/// <summary>
/// DEVELOPMENT ONLY: Provides complete database reset functionality.
/// Deletes local database file, forcing a clean start.
/// NOTE: Drive files should be manually deleted from Google Drive if needed.
/// </summary>
public class DatabaseResetService(
    ILogger<DatabaseResetService> logger,
    AppDbContext dbContext)
{
    /// <summary>
    /// Completely resets the database by:
    /// 1. Closing all connections
    /// 2. Deleting local database files
    /// 3. Recreating fresh database schema
    /// NOTE: You need to manually delete Drive files from Google Drive folder.
    /// </summary>
    public async Task ResetDatabaseCompletelyAsync()
    {
        logger.LogWarning("DATABASE RESET: Starting complete database reset...");

        try
        {
            // Step 1: Close all database connections
            logger.LogInformation("DATABASE RESET: Closing database connections...");
            await dbContext.Database.CloseConnectionAsync();

            // Step 2: Delete local database files
            var dbPath = GetDatabasePath();
            if (!string.IsNullOrEmpty(dbPath))
            {
                DeleteLocalDatabaseFiles(dbPath);
            }

            // Step 3: Recreate database schema
            logger.LogInformation("DATABASE RESET: Creating fresh database schema...");
            await dbContext.Database.EnsureCreatedAsync();

            logger.LogWarning("DATABASE RESET: Complete! Database has been reset successfully.");
            logger.LogInformation("DATABASE RESET: Don't forget to manually delete Drive backup files if needed!");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "DATABASE RESET: Failed to reset database");
            throw;
        }
    }

    private string? GetDatabasePath()
    {
        try
        {
            var connection = dbContext.Database.GetDbConnection();
            // For SQLite, the DataSource property contains the file path
            return connection.DataSource;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not determine database path");
            return null;
        }
    }

    private void DeleteLocalDatabaseFiles(string dbPath)
    {
        try
        {
            // Delete main database file
            if (File.Exists(dbPath))
            {
                logger.LogInformation("DATABASE RESET: Deleting {DbPath}", dbPath);
                File.Delete(dbPath);
            }

            // Delete WAL file if it exists
            var walPath = $"{dbPath}-wal";
            if (File.Exists(walPath))
            {
                logger.LogInformation("DATABASE RESET: Deleting {WalPath}", walPath);
                File.Delete(walPath);
            }

            // Delete SHM file if it exists
            var shmPath = $"{dbPath}-shm";
            if (File.Exists(shmPath))
            {
                logger.LogInformation("DATABASE RESET: Deleting {ShmPath}", shmPath);
                File.Delete(shmPath);
            }

            logger.LogInformation("DATABASE RESET: Local database files deleted");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "DATABASE RESET: Error deleting local database files");
            throw;
        }
    }
}
