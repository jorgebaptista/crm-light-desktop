namespace CRMLight.Services.GoogleDrive;

public class CloudBackupState
{
    public string? FileId { get; set; }
    public DateTimeOffset? LastRemoteModifiedUtc { get; set; }
    public string? LastRemoteMd5 { get; set; }
    public string? LastRemoteEtag { get; set; }
    public long? LastRemoteSizeBytes { get; set; }
    public string? LastLocalSnapshotMd5 { get; set; }
    public DateTimeOffset? LastSyncUtc { get; set; }
    public DateTimeOffset? LastAttemptUtc { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset? NextRetryUtc { get; set; }
    public bool CheckRemoteOnStartup { get; set; }
    public int MinUploadIntervalSeconds { get; set; } = 10;
    public int MaxStalenessSeconds { get; set; } = 60;
    public CloudBackupFileLocation FileLocation { get; set; } = CloudBackupFileLocation.MyDrive;
    public string FileName { get; set; } = "CRMLight.db";
    public bool HasPendingChanges { get; set; } = false;
    public int ConsecutiveFailures { get; set; } = 0;

    /// <summary>
    /// The email of the connected Google account, persisted across app restarts.
    /// </summary>
    public string? ConnectedEmail { get; set; }
}
