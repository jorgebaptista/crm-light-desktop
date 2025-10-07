using System;

namespace CRMLight.Services.GoogleDrive;

public record CloudBackupStatus(
    CloudBackupConnectionState ConnectionState,
    CloudBackupSyncState SyncState,
    DateTimeOffset? LastSuccessfulSyncUtc,
    bool HasPendingChanges,
    string? LastError,
    CloudBackupConflictInfo? Conflict,
    DateTimeOffset? LastAttemptUtc,
    DateTimeOffset? NextRetryUtc,
    int ConsecutiveFailures,
    long BytesUploadedTotal,
    int UploadCount)
{
    public static CloudBackupStatus Disconnected() => new(
        CloudBackupConnectionState.Disconnected,
        CloudBackupSyncState.Idle,
        null,
        false,
        null,
        null,
        null,
        null,
        0,
        0,
        0);
}
