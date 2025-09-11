namespace CRMLight.Services.GoogleDrive;

public enum CloudBackupConnectionState
{
    Disconnected,
    Connected,
    ReauthRequired,
    Conflict
}

public enum CloudBackupSyncState
{
    Idle,
    Syncing,
    Conflict,
    Error
}

public enum CloudBackupFileLocation
{
    MyDrive,
    AppDataFolder
}
