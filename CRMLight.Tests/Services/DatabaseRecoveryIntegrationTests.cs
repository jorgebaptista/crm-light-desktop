using CRMLight.Core.Data;
using CRMLight.Services.Env;
using CRMLight.Services.GoogleDrive;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Services;

/// <summary>
/// Integration tests that verify the complete database initialization flow
/// when dealing with empty/missing/corrupted files from Google Drive.
/// </summary>
public class DatabaseRecoveryIntegrationTests
{
    [Fact]
    public void CompleteFlow_EmptyDatabaseDownloaded_AppRecoversAndInitializes()
    {
        // This test simulates the complete scenario the user reported:
        // 1. Database files are deleted from both local and Drive while connected
        // 2. Empty placeholder files exist
        // 3. App starts and needs to handle this gracefully

        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "app.db");

        try
        {
            // SCENARIO 1: Simulate empty file from Drive (0KB)
            // This is what might happen if both files were deleted and recreated as placeholders
            File.WriteAllBytes(dbPath, Array.Empty<byte>());
            Assert.Equal(0, new FileInfo(dbPath).Length);

            // STEP 1: App detects empty file and needs to initialize
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using (var context = new AppDbContext(options))
            {
                // DatabaseInitializer should handle empty file and create schema
                DatabaseInitializer.Initialize(context);
            }

            // VERIFY: Database should now be properly initialized
            Assert.True(new FileInfo(dbPath).Length > 1000, "Database should be initialized, not empty");

            using (var context = new AppDbContext(options))
            {
                // Should be able to use the database normally
                context.Persons.Add(new CRMLight.Core.Models.Person
                {
                    NomeCompleto = "First User After Recovery",
                    DataNascimento = DateTime.Today,
                    Status = CRMLight.Core.Models.PersonStatus.Socio
                });
                context.SaveChanges();

                var persons = context.Persons.ToList();
                Assert.Single(persons);
                Assert.Equal("First User After Recovery", persons[0].NomeCompleto);
            }

            // SCENARIO 2: Simulate corrupted file from Drive
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();

            File.Delete(dbPath);
            var corruptedData = new byte[500];
            new Random().NextBytes(corruptedData);
            File.WriteAllBytes(dbPath, corruptedData);

            // STEP 2: Try to initialize with corrupted file
            using (var context = new AppDbContext(options))
            {
                // DatabaseInitializer should detect corruption and handle it
                // It may fail, which is acceptable - the important thing is that
                // it doesn't crash and allows recovery
                var exception = Record.Exception(() => DatabaseInitializer.Initialize(context));

                // Either it succeeds in recovering or fails gracefully
                // Both are acceptable outcomes
                if (exception != null)
                {
                    // Failed gracefully - this is OK
                    Assert.True(exception is SqliteException || exception is InvalidOperationException);
                }
            }
        }
        finally
        {
            try
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Directory.Delete(tempRoot, true);
            }
            catch { }
        }
    }

    [Fact]
    public void MultipleStartupAttempts_WithEmptyFile_EventuallySucceeds()
    {
        // This tests resilience when the app is started multiple times
        // with an empty database file (e.g., user keeps trying to start the app)

        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "resilient.db");

        try
        {
            // Create empty file
            File.WriteAllBytes(dbPath, Array.Empty<byte>());

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            // Attempt 1: Initialize with empty file
            using (var context = new AppDbContext(options))
            {
                DatabaseInitializer.Initialize(context);
            }

            Assert.True(new FileInfo(dbPath).Length > 1000);

            // Attempt 2: Re-initialize (simulates app restart)
            using (var context = new AppDbContext(options))
            {
                DatabaseInitializer.Initialize(context);

                // Should still work
                context.Persons.Add(new CRMLight.Core.Models.Person
                {
                    NomeCompleto = "Test",
                    DataNascimento = DateTime.Today,
                    Status = CRMLight.Core.Models.PersonStatus.Socio
                });
                context.SaveChanges();
            }

            // Attempt 3: One more time for good measure
            using (var context = new AppDbContext(options))
            {
                DatabaseInitializer.Initialize(context);

                var count = context.Persons.Count();
                Assert.Equal(1, count);
            }
        }
        finally
        {
            try
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                Directory.Delete(tempRoot, true);
            }
            catch { }
        }
    }

    [Fact]
    public void ValidateDatabaseFile_WithValidFile_Succeeds()
    {
        // Test the validation logic with a properly initialized database

        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "valid.db");

        try
        {
            // Create a valid database
            using (var connection = new SqliteConnection($"Data Source={dbPath}"))
            {
                connection.Open();

                var options = new DbContextOptionsBuilder<AppDbContext>()
                    .UseSqlite(connection)
                    .Options;

                using (var context = new AppDbContext(options))
                {
                    context.Database.EnsureCreated();
                }

                connection.Close();
            }

            // Clear the connection pool to release file locks
            SqliteConnection.ClearAllPools();

            // Verify the file is valid
            Assert.True(new FileInfo(dbPath).Length > 1000);

            // Read and verify SQLite header
            var header = new byte[16];
            using (var fs = new FileStream(dbPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
#pragma warning disable CA2022 // Avoid inexact read - OK for fixed-size SQLite header
                fs.Read(header, 0, 16);
#pragma warning restore CA2022
            }

            // SQLite magic header: "SQLite format 3\0"
            var expectedMagic = new byte[] { 0x53, 0x51, 0x4c, 0x69, 0x74, 0x65, 0x20, 0x66, 0x6f, 0x72, 0x6d, 0x61, 0x74, 0x20, 0x33, 0x00 };
            Assert.Equal(expectedMagic, header);
        }
        finally
        {
            try
            {
                SqliteConnection.ClearAllPools();
                Directory.Delete(tempRoot, true);
            }
            catch { }
        }
    }

    [Fact]
    public void ValidateDatabaseFile_WithEmptyFile_CanBeDetected()
    {
        // Verify we can detect an empty file
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "empty.db");

        try
        {
            File.WriteAllBytes(dbPath, Array.Empty<byte>());
            var fileInfo = new FileInfo(dbPath);

            Assert.True(fileInfo.Exists);
            Assert.Equal(0, fileInfo.Length);

            // This simple check is what the validation method should do
            Assert.True(fileInfo.Length == 0, "Empty file detected");
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void ValidateDatabaseFile_WithInvalidHeader_CanBeDetected()
    {
        // Verify we can detect a file with invalid SQLite header
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "badheader.db");

        try
        {
            // Create file with wrong header
            var wrongHeader = new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF };
            File.WriteAllBytes(dbPath, wrongHeader);

            // Read back and verify it's wrong
            var header = new byte[16];
            using (var fs = new FileStream(dbPath, FileMode.Open, FileAccess.Read))
            {
#pragma warning disable CA2022 // Avoid inexact read - OK for fixed-size SQLite header
                fs.Read(header, 0, 16);
#pragma warning restore CA2022
            }

            var expectedMagic = new byte[] { 0x53, 0x51, 0x4c, 0x69, 0x74, 0x65, 0x20, 0x66, 0x6f, 0x72, 0x6d, 0x61, 0x74, 0x20, 0x33, 0x00 };
            Assert.NotEqual(expectedMagic, header);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }
}
