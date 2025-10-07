using System.IO;
using System.Threading.Tasks;
using CRMLight.Services.GoogleDrive;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CRMLight.Tests.Services;

public class SqliteSnapshotServiceTests
{
    [Fact]
    public async Task CreateSnapshotAsync_CreatesIndependentCopy()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "crmlight-tests", Path.GetRandomFileName());
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "test.db");

        await using (var connection = new SqliteConnection($"Data Source={dbPath}"))
        {
            await connection.OpenAsync();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "CREATE TABLE Demo(Id INTEGER PRIMARY KEY, Name TEXT); INSERT INTO Demo(Name) VALUES ('Test');";
            await cmd.ExecuteNonQueryAsync();
        }

        var snapshotDir = Path.Combine(tempRoot, "snapshots");
        var snapshotService = new SqliteSnapshotService(dbPath, snapshotDir);
        var result = await snapshotService.CreateSnapshotAsync();

        Assert.NotEqual(dbPath, result.Path);
        Assert.True(File.Exists(result.Path));
        Assert.True(result.SizeBytes > 0);

        // Cleanup is deliberately skipped to avoid file locking races on Windows CI.
    }
}
