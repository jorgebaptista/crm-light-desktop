using CRMLight.Core.Constants;

namespace CRMLight.Services.GoogleDrive;

public class CloudBackupStartupManager(ICloudBackupService backupService)
{
    private readonly ICloudBackupService backupService = backupService;

    public void ScheduleStartupCheck()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                // Wait for app to fully initialize before checking for remote updates
                await Task.Delay(DriveConstants.StartupCheckDelay);
                await backupService.CheckRemoteForNewerCopyAsync();
            }
            catch
            {
                // Swallow startup check errors; status service will handle retries later.
            }
        });
    }
}
