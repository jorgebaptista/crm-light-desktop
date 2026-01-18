namespace CRMLight.Services.GoogleDrive;

public interface ICloudBackupService
{
    bool IsConnected { get; }
    bool IsSyncInProgress { get; }
    DateTimeOffset? LastSuccessfulSync { get; }
    CloudBackupStatus CurrentStatus { get; }
    DateTimeOffset? LastStartupRestoreUtc { get; }

    /// <summary>
    /// Gets the email of the connected Google account, or null if not connected.
    /// </summary>
    string? ConnectedEmail { get; }

    event EventHandler? StatusChanged;

    Task<bool> ConnectAsync(CancellationToken cancellationToken = default);

    Task DisconnectAsync(CancellationToken cancellationToken = default);

    Task UploadDatabaseAsync(CancellationToken cancellationToken = default);

    Task<DateTimeOffset?> GetRemoteLastModifiedAsync(CancellationToken cancellationToken = default);

    Task<bool> CheckRemoteForNewerCopyAsync(bool force = false, CancellationToken cancellationToken = default);

    CloudBackupConflictInfo? GetPendingConflict();

    Task ResolveConflictOverwriteRemoteAsync(CancellationToken cancellationToken = default);

    Task ResolveConflictReplaceLocalAsync(CancellationToken cancellationToken = default);

    Task ResolveConflictKeepBothAsync(CancellationToken cancellationToken = default);

    Task<string> ExportLocalCopyAsync(CancellationToken cancellationToken = default);

    Task ForceRelinkAsync(CancellationToken cancellationToken = default);

    Task RestoreFromCloudAsync(CancellationToken cancellationToken = default);

    Task ResetSyncStateAsync(CancellationToken cancellationToken = default);

    CloudBackupConfiguration GetConfiguration();
}
