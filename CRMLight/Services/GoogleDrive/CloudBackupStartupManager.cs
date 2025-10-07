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
                await Task.Delay(TimeSpan.FromSeconds(2));
                await backupService.CheckRemoteForNewerCopyAsync();
            }
            catch
            {
                // Swallow startup check errors; status service will handle retries later.
            }
        });
    }
}
