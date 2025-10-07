using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.Maui.Storage;

namespace CRMLight.Services.GoogleDrive;

public class SqliteSnapshotService
{
    private readonly string databasePath;
    private readonly string snapshotRoot;

    public SqliteSnapshotService(string databasePath, string? snapshotDirectory = null)
    {
        this.databasePath = databasePath;
        snapshotRoot = snapshotDirectory ?? Path.Combine(FileSystem.CacheDirectory, "crmlight-snapshots");
    }

    public async Task<SqliteSnapshotResult> CreateSnapshotAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(snapshotRoot);
        var uniqueId = Guid.NewGuid().ToString("N");
        var snapshotPath = Path.Combine(snapshotRoot, $"db-snapshot-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{uniqueId}.sqlite");

        await using (var source = new SqliteConnection($"Data Source={databasePath};Mode=ReadWrite"))
        {
            await source.OpenAsync(cancellationToken);
            await using var destination = new SqliteConnection($"Data Source={snapshotPath};Mode=ReadWriteCreate");
            await destination.OpenAsync(cancellationToken);

            await using (var command = source.CreateCommand())
            {
                command.CommandText = "PRAGMA wal_checkpoint(FULL);";
#if NET9_0_OR_GREATER
                await command.ExecuteNonQueryAsync(cancellationToken);
#else
                await command.ExecuteNonQueryAsync();
#endif
            }

            source.BackupDatabase(destination);
        }

        var md5 = await ComputeMd5Async(snapshotPath, cancellationToken);
        var fileInfo = new FileInfo(snapshotPath);
        return new SqliteSnapshotResult(snapshotPath, md5, fileInfo.Length, DateTimeOffset.UtcNow);
    }

    private static async Task<string> ComputeMd5Async(string filePath, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var md5 = MD5.Create();
        var hash = await md5.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }
}

public record SqliteSnapshotResult(string Path, string Md5, long SizeBytes, DateTimeOffset CreatedUtc);
