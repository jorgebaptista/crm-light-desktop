using CRMLight.Core.Constants;
using CRMLight.Core.Data;
using CRMLight.Core.Services;
using CRMLight.Services.GoogleDrive;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services.Env;

/// <summary>
/// DEVELOPMENT ONLY: Provides complete database reset functionality.
/// Deletes local database file AND cloud backup files, forcing a clean start.
/// </summary>
public class DatabaseResetService(
    ILogger<DatabaseResetService> logger,
    ICloudBackupService cloudBackupService,
    IDatabasePathProvider databasePathProvider,
    IServiceProvider serviceProvider)
{
    /// <summary>
    /// Completely resets the database by:
    /// 1. Disconnecting from cloud backup
    /// 2. Clearing ALL SQLite connection pools
    /// 3. Deleting local database files
    /// 4. Recreating fresh database with schema
    /// 5. Resetting sync state so new DB will upload to Drive
    /// </summary>
    public async Task ResetDatabaseCompletelyAsync()
    {
        logger.LogWarning("DATABASE RESET: Starting complete database reset...");

        try
        {
            // Step 1: Disconnect from cloud backup first
            if (cloudBackupService.IsConnected)
            {
                logger.LogInformation("DATABASE RESET: Disconnecting from cloud backup...");
                await cloudBackupService.DisconnectAsync();
            }

            // Step 2: Clear ALL SQLite connection pools to release file locks
            var dbPath = databasePathProvider.GetDatabasePath();
            logger.LogInformation("DATABASE RESET: Clearing SQLite connection pools...");
            SqliteConnection.ClearAllPools();

            // Give OS a moment to release file handles
            await Task.Delay(DriveConstants.DatabaseLockTimeout);

            // Step 3: Delete local database files
            if (!string.IsNullOrEmpty(dbPath))
            {
                DeleteLocalDatabaseFiles(dbPath);
            }

            // Step 4: Recreate the database immediately with proper schema
            logger.LogInformation("DATABASE RESET: Recreating database with schema...");
            await RecreateDatabase();

            // Step 5: Reset cloud backup state to force fresh upload on next sync
            logger.LogInformation("DATABASE RESET: Resetting cloud backup state...");
            await cloudBackupService.ResetSyncStateAsync();

            logger.LogWarning("DATABASE RESET: Complete! Fresh database created and ready to sync.");
            logger.LogInformation("DATABASE RESET: New empty database will be uploaded to Google Drive on next sync.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "DATABASE RESET: Failed to reset database");
            throw;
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

    /// <summary>
    /// Recreates the database with proper schema initialization.
    /// Creates a fresh DbContext to ensure clean state.
    /// </summary>
    private async Task RecreateDatabase()
    {
        try
        {
            // Create a new scope to get a fresh DbContext
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            logger.LogInformation("DATABASE RESET: Initializing new database with schema...");

            // Initialize the database using the same logic as startup
            DatabaseInitializer.Initialize(dbContext);

            logger.LogInformation("DATABASE RESET: Database recreated successfully with schema");

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "DATABASE RESET: Error recreating database");
            throw;
        }
    }
}
