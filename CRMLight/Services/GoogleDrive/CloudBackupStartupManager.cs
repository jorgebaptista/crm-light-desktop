using System;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;

namespace CRMLight.Services.GoogleDrive;

public class CloudBackupStartupManager
{
    private readonly ICloudBackupService backupService;

    public CloudBackupStartupManager(ICloudBackupService backupService)
    {
        this.backupService = backupService;
    }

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
