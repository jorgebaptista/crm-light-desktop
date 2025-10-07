namespace CRMLight.Services.GoogleDrive;

public record CloudBackupConfiguration(
    string FileName,
    CloudBackupFileLocation FileLocation,
    int MinUploadIntervalSeconds,
    bool CheckRemoteOnStartup,
    int MaxStalenessSeconds);
