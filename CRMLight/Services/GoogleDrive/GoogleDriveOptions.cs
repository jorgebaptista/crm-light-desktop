namespace CRMLight.Services.GoogleDrive;

public class GoogleDriveOptions
{
    public string ClientId { get; set; } = GetGoogleCredential("CRMLIGHT_GOOGLE_CLIENT_ID");
    public string ClientSecret { get; set; } = GetGoogleCredential("CRMLIGHT_GOOGLE_CLIENT_SECRET");
    public string RedirectUri { get; set; } = Environment.GetEnvironmentVariable("CRMLIGHT_GOOGLE_REDIRECT_URI") ?? "http://localhost";
    public string ApplicationName { get; set; } = "CRMLight";
    public string DatabaseFileName { get; set; } = "CRMLight.db";

    // Nested path under a common root folder
    public string DriveFolderName { get; set; } = "CRMLightDesktop/Backups";

    public string TokenStoreKey { get; set; } = "crm_light_desktop_drive_token";
    public int DefaultMinUploadIntervalSeconds { get; set; } = 5;
    public int DefaultMaxStalenessSeconds { get; set; } = 60;
    public bool DefaultCheckRemoteOnStartup { get; set; } = true;
    public CloudBackupFileLocation DefaultFileLocation { get; set; } = CloudBackupFileLocation.MyDrive;
    public string DefaultFileName { get; set; } = "CRMLight.db";

    // Root folder for non-DB attachments (e.g., receipts)
    public string AttachmentsRootFolderName { get; set; } =
        Environment.GetEnvironmentVariable("CRMLIGHT_DRIVE_ATTACHMENTS_ROOT") ?? "CRMLightDesktop/Attachments";

    /// <summary>
    /// Gets a required Google Drive credential from environment variables.
    /// Returns placeholder value to allow app to start, but will fail when attempting to use Drive features.
    /// This prevents crash on startup while still requiring proper configuration for backup functionality.
    /// </summary>
    private static string GetGoogleCredential(string environmentVariableName)
    {
        var value = Environment.GetEnvironmentVariable(environmentVariableName);

        // Allow placeholder values during development, but log warning
        if (DatabasePathProvider.IsDemo || string.IsNullOrWhiteSpace(value) || value.Contains("PLACEHOLDER"))
        {
            // Return placeholder to allow app to start
            // The GoogleDriveBackupService will handle the invalid credentials gracefully
            return $"PLACEHOLDER_{environmentVariableName}";
        }

        return value;
    }
}
