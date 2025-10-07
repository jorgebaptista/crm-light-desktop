using System;
using System.Threading;
using System.Threading.Tasks;

namespace CRMLight.Services.GoogleDrive;

public interface ICloudBackupService
{
    bool IsConnected { get; }
    bool IsSyncInProgress { get; }
    DateTimeOffset? LastSuccessfulSync { get; }
    CloudBackupStatus CurrentStatus { get; }
    DateTimeOffset? LastStartupRestoreUtc { get; }

    event EventHandler? StatusChanged;

    Task<bool> ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    Task UploadDatabaseAsync(CancellationToken cancellationToken = default);
    Task<DateTimeOffset?> GetRemoteLastModifiedAsync(CancellationToken cancellationToken = default);
    Task<bool> CheckRemoteForNewerCopyAsync(CancellationToken cancellationToken = default);

    CloudBackupConflictInfo? GetPendingConflict();
    Task ResolveConflictOverwriteRemoteAsync(CancellationToken cancellationToken = default);
    Task ResolveConflictReplaceLocalAsync(CancellationToken cancellationToken = default);
    Task ResolveConflictKeepBothAsync(CancellationToken cancellationToken = default);

    Task<string> ExportLocalCopyAsync(CancellationToken cancellationToken = default);
    Task ForceRelinkAsync(CancellationToken cancellationToken = default);
    Task RestoreFromCloudAsync(CancellationToken cancellationToken = default);

    Task UpdateCheckRemoteOnStartupAsync(bool enabled);
    Task UpdateMinUploadIntervalAsync(int seconds);
    Task UpdateMaxStalenessSecondsAsync(int seconds);
    Task UpdateFileLocationAsync(CloudBackupFileLocation location);
    Task UpdateFileNameAsync(string fileName);
    CloudBackupConfiguration GetConfiguration();
}
