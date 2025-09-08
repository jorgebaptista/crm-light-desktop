using System;

namespace CRMLight.Services.GoogleDrive;

public class CloudBackupConflictInfo
{
    public string SnapshotPath { get; set; } = string.Empty;
    public string? LocalMd5 { get; set; }
        = null;
    public DateTimeOffset LocalSnapshotTimeUtc { get; set; }
        = DateTimeOffset.UtcNow;
    public string? RemoteMd5 { get; set; }
        = null;
    public DateTimeOffset? RemoteModifiedUtc { get; set; }
        = null;
    public long? RemoteSizeBytes { get; set; }
        = null;
}
