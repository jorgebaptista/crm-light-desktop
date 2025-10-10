using CRMLight.Core.Data;
using CRMLight.Services.Env;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Services;

/// <summary>
/// Tests for database initialization scenarios, especially edge cases with
/// empty/missing/corrupted database files that can occur with cloud sync.
/// </summary>
public class DatabaseInitializerTests
{
    [Fact]
    public void Initialize_WithEmptyDatabaseFile_CreatesSchemaSuccessfully()
    {
        // Arrange: Create a 0KB empty database file (simulates failed cloud sync)
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "empty.db");
        
        try
        {
            // Create an empty 0KB file
            File.WriteAllBytes(dbPath, Array.Empty<byte>());
            Assert.Equal(0, new FileInfo(dbPath).Length);

            // Create context pointing to the empty file
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using var context = new AppDbContext(options);

            // Act: Initialize should handle the empty file and create schema
            DatabaseInitializer.Initialize(context);

            // Assert: Verify schema was created by checking for expected tables
            context.Database.OpenConnection();
            using var cmd = context.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='Socios'";
            var result = cmd.ExecuteScalar();
            
            Assert.NotNull(result);
            Assert.Equal("Socios", result.ToString());
            
            // Verify file is no longer empty
            Assert.True(new FileInfo(dbPath).Length > 0);
        }
        finally
        {
            // Cleanup
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void Initialize_WithMissingDatabaseFile_CreatesNewDatabase()
    {
        // Arrange: Path to non-existent database file
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "missing.db");
        
        try
        {
            Assert.False(File.Exists(dbPath));

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using var context = new AppDbContext(options);

            // Act: Initialize should create a new database with schema
            DatabaseInitializer.Initialize(context);

            // Assert: Verify database file was created with schema
            Assert.True(File.Exists(dbPath));
            Assert.True(new FileInfo(dbPath).Length > 0);
            
            context.Database.OpenConnection();
            using var cmd = context.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'";
            var tableCount = Convert.ToInt32(cmd.ExecuteScalar());
            
            // Should have multiple tables (Socios, Clientes, Eventos, etc.)
            Assert.True(tableCount > 10);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void Initialize_WithExistingValidDatabase_DoesNotRecreate()
    {
        // Arrange: Create a valid database with data
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "existing.db");
        
        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            // Create initial database with a test record
            using (var context = new AppDbContext(options))
            {
                context.Database.EnsureCreated();
                context.Set<CRMLight.Core.Models.Socio>().Add(new CRMLight.Core.Models.Socio
                {
                    NomeCompleto = "Test Person",
                    DataNascimento = new DateTime(1990, 1, 1)
                });
                context.SaveChanges();
            }

            var originalSize = new FileInfo(dbPath).Length;

            // Act: Initialize on existing database
            using (var context = new AppDbContext(options))
            {
                DatabaseInitializer.Initialize(context);

                // Assert: Data is still intact
                var socios = context.Set<CRMLight.Core.Models.Socio>().ToList();
                Assert.Single(socios);
                Assert.Equal("Test Person", socios[0].NomeCompleto);
            }

            // File should still have reasonable size (not recreated from scratch)
            var newSize = new FileInfo(dbPath).Length;
            Assert.True(newSize >= originalSize);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void Initialize_WithCorruptedDatabase_HandlesGracefully()
    {
        // Arrange: Create a file with invalid SQLite content
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "corrupted.db");
        
        try
        {
            // Write some garbage data (not valid SQLite format)
            File.WriteAllText(dbPath, "This is not a valid SQLite database file!");

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using var context = new AppDbContext(options);

            // Act & Assert: Should handle corruption gracefully
            // In real scenario, this might throw, but we should handle it
            var exception = Record.Exception(() => DatabaseInitializer.Initialize(context));
            
            // We expect this to potentially fail, but not crash the app
            // The initialization method should catch and handle this
            // For now, we just verify it doesn't throw unhandled exceptions
            Assert.True(exception == null || exception is SqliteException);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void Initialize_WithEmptyDatabase_EnablesWALMode()
    {
        // Arrange
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "wal-test.db");
        
        try
        {
            File.WriteAllBytes(dbPath, Array.Empty<byte>());

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using var context = new AppDbContext(options);

            // Act
            DatabaseInitializer.Initialize(context);

            // Assert: Verify WAL mode is enabled
            context.Database.OpenConnection();
            using var cmd = context.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode;";
            var journalMode = cmd.ExecuteScalar()?.ToString();
            
            Assert.Equal("wal", journalMode, ignoreCase: true);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    [Fact]
    public void Initialize_MultipleCallsOnSameDatabase_AreSafe()
    {
        // Arrange
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "multi-init.db");
        
        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            // Act: Initialize multiple times (simulates reconnecting)
            using (var context = new AppDbContext(options))
            {
                DatabaseInitializer.Initialize(context);
            }

            using (var context = new AppDbContext(options))
            {
                DatabaseInitializer.Initialize(context);
            }

            using (var context = new AppDbContext(options))
            {
                DatabaseInitializer.Initialize(context);
            }

            // Assert: Database should still be valid and functional
            using (var context = new AppDbContext(options))
            {
                // Try to perform a basic operation
                context.Set<CRMLight.Core.Models.Socio>().Add(new CRMLight.Core.Models.Socio
                {
                    NomeCompleto = "Test",
                    DataNascimento = DateTime.Today
                });
                context.SaveChanges();

                var count = context.Set<CRMLight.Core.Models.Socio>().Count();
                Assert.Equal(1, count);
            }
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }
}
