using System;

namespace CRMLight.Services.GoogleDrive;

public class GoogleDriveOptions
{
    public string ClientId { get; set; } = Environment.GetEnvironmentVariable("CRMLIGHT_GOOGLE_CLIENT_ID") ?? "PLACEHOLDER_CLIENT_ID";
    public string ClientSecret { get; set; } = Environment.GetEnvironmentVariable("CRMLIGHT_GOOGLE_CLIENT_SECRET") ?? "PLACEHOLDER_CLIENT_SECRET";
    public string RedirectUri { get; set; } = Environment.GetEnvironmentVariable("CRMLIGHT_GOOGLE_REDIRECT_URI") ?? "http://localhost";
    public string ApplicationName { get; set; } = "CRMLight";
    public string DatabaseFileName { get; set; } = "CRMLight.db";
    public string DriveFolderName { get; set; } = "CRMLight Backups";
    public string TokenStoreKey { get; set; } = "google_drive_token_store";
    public string FileIdPreferenceKey { get; set; } = "GoogleDriveDatabaseFileId";
    public int DefaultMinUploadIntervalSeconds { get; set; } = 10;
    public int DefaultMaxStalenessSeconds { get; set; } = 60;
    public bool DefaultCheckRemoteOnStartup { get; set; } = false;
    public CloudBackupFileLocation DefaultFileLocation { get; set; } = CloudBackupFileLocation.MyDrive;
    public string DefaultFileName { get; set; } = "CRMLight.db";
}
