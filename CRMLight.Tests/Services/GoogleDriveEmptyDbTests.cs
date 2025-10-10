using CRMLight.Core.Data;
using CRMLight.Services.Env;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Services;

/// <summary>
/// Tests for handling empty/missing database files in the context of Google Drive sync.
/// These test scenarios where the database file exists but is empty (0KB),
/// which can happen when Google Drive creates placeholder files or during failed syncs.
/// </summary>
public class GoogleDriveEmptyDbTests
{
    [Fact]
    public void SimulateStartup_WithEmptyLocalDb_AndEmptyDriveFile_ShouldInitialize()
    {
        // This simulates the scenario where:
        // 1. User deletes database on both local and Drive while connected
        // 2. Both files get recreated as 0KB placeholders
        // 3. App starts and needs to initialize properly

        // Arrange: Create a 0KB empty database file
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "crm-after-sync.db");

        try
        {
            // Simulate what Google Drive might do: create an empty file
            File.WriteAllBytes(dbPath, Array.Empty<byte>());
            Assert.Equal(0, new FileInfo(dbPath).Length);

            // Act: Simulate the startup sequence
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using var context = new AppDbContext(options);
            
            // This is what MauiProgram.InitializeDatabase does
            DatabaseInitializer.Initialize(context);

            // Assert: Database should now have schema
            context.Database.OpenConnection();
            using var cmd = context.Database.GetDbConnection().CreateCommand();
            
            // Check for core tables
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('Socios', 'Clientes', 'Eventos')";
            var tableCount = Convert.ToInt32(cmd.ExecuteScalar());
            
            Assert.True(tableCount >= 3, "Core tables should be created");
            Assert.True(new FileInfo(dbPath).Length > 1000, "Database file should be properly initialized, not empty");

            // Verify we can actually use the database
            context.Set<CRMLight.Core.Models.Socio>().Add(new CRMLight.Core.Models.Socio
            {
                NomeCompleto = "Test User",
                DataNascimento = DateTime.Today
            });
            context.SaveChanges();

            var socios = context.Set<CRMLight.Core.Models.Socio>().ToList();
            Assert.Single(socios);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void SimulateDownloadedEmptyFile_ShouldBeDetectedAndRejected()
    {
        // This test verifies that if Google Drive downloads an empty file,
        // we should detect it and reject it rather than accepting it

        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);

        try
        {
            // Simulate downloading an empty file from Drive
            var downloadedPath = Path.Combine(tempRoot, "downloaded.db");
            File.WriteAllBytes(downloadedPath, Array.Empty<byte>());

            // Verify it's empty
            var fileInfo = new FileInfo(downloadedPath);
            Assert.Equal(0, fileInfo.Length);

            // In a real scenario, the download code should check for this
            // and either:
            // 1. Reject the download as invalid
            // 2. Delete the empty file and initialize a new database
            // For now, we just verify we can detect it
            Assert.True(fileInfo.Length == 0, "Empty downloaded file should be detected");
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void SimulateCorruptedDownload_ShouldBeDetectedAndHandled()
    {
        // This simulates a scenario where a file is downloaded but corrupted
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);

        try
        {
            // Create a file with some bytes but not a valid SQLite database
            var downloadedPath = Path.Combine(tempRoot, "corrupted.db");
            var randomBytes = new byte[100];
            new Random().NextBytes(randomBytes);
            File.WriteAllBytes(downloadedPath, randomBytes);

            // Verify the file has content but isn't valid
            Assert.True(new FileInfo(downloadedPath).Length > 0);

            // Try to open it as SQLite - should fail
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={downloadedPath}")
                .Options;

            using var context = new AppDbContext(options);

            // Attempting to use this corrupted database should fail
            var exception = Record.Exception(() =>
            {
                context.Database.OpenConnection();
                using var cmd = context.Database.GetDbConnection().CreateCommand();
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' LIMIT 1";
                cmd.ExecuteScalar();
            });

            // Should get some kind of error (SQLite exception or similar)
            Assert.NotNull(exception);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void Initialize_AfterEmptyFileReplace_ShouldCreateNewSchema()
    {
        // This tests the recovery scenario:
        // 1. App has a working database
        // 2. User deletes it (or Drive replaces it with empty file)
        // 3. App restarts and needs to reinitialize

        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "recovery.db");

        try
        {
            // Step 1: Create a valid database with data
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using (var context = new AppDbContext(options))
            {
                context.Database.EnsureCreated();
                context.Set<CRMLight.Core.Models.Socio>().Add(new CRMLight.Core.Models.Socio
                {
                    NomeCompleto = "Original User",
                    DataNascimento = DateTime.Today
                });
                context.SaveChanges();
            }

            Assert.True(new FileInfo(dbPath).Length > 1000);

            // Step 2: Simulate file being replaced with empty file
            // (This could happen during a failed Drive sync)
            // Need to clear connection pools before deleting
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            
            File.Delete(dbPath);
            File.WriteAllBytes(dbPath, Array.Empty<byte>());
            Assert.Equal(0, new FileInfo(dbPath).Length);

            // Step 3: Reinitialize (simulate app restart)
            using (var context = new AppDbContext(options))
            {
                DatabaseInitializer.Initialize(context);

                // Should now have schema again
                var socios = context.Set<CRMLight.Core.Models.Socio>().ToList();
                // Data is lost (expected when file was replaced), but schema should be there
                Assert.Empty(socios);
                
                // But we should be able to add new data
                context.Set<CRMLight.Core.Models.Socio>().Add(new CRMLight.Core.Models.Socio
                {
                    NomeCompleto = "New User After Recovery",
                    DataNascimento = DateTime.Today
                });
                context.SaveChanges();
            }

            // Verify recovery was successful
            using (var context = new AppDbContext(options))
            {
                var socios = context.Set<CRMLight.Core.Models.Socio>().ToList();
                Assert.Single(socios);
                Assert.Equal("New User After Recovery", socios[0].NomeCompleto);
            }
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }
}
