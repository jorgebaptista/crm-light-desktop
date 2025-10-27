using CRMLight.Core.Constants;
using CRMLight.Core.Services;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services.GoogleDrive;

public class DatabaseSyncCoordinator(ICloudBackupService backupService, ILogger<DatabaseSyncCoordinator> logger, TimeSpan debounceInterval) : IDatabaseSyncCoordinator
{
    private readonly ICloudBackupService backupService = backupService;
    private readonly ILogger<DatabaseSyncCoordinator> logger = logger;
    private readonly TimeSpan debounce = debounceInterval;
    private readonly Lock gate = new();
    private CancellationTokenSource? debounceCts;
    private readonly SemaphoreSlim uploadLock = new(1, 1);

    public DatabaseSyncCoordinator(ICloudBackupService backupService, ILogger<DatabaseSyncCoordinator> logger)
        : this(backupService, logger, DriveConstants.ChangeDebounceDelay)
    {
    }

    public Task NotifyDatabaseChangedAsync()
    {
        if (!backupService.IsConnected)
        {
            logger.LogDebug("DB change detected but Drive is not connected; skipping auto-sync");
            return Task.CompletedTask;
        }

        CancellationTokenSource? previous;
        lock (gate)
        {
            previous = debounceCts;
            debounceCts = new CancellationTokenSource();
            logger.LogDebug("Scheduling Drive upload in {DebounceSeconds}s", debounce.TotalSeconds);
            _ = ScheduleSyncAsync(debounceCts.Token);
        }

        previous?.Cancel();
        previous?.Dispose();
        return Task.CompletedTask;
    }

    private async Task ScheduleSyncAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(debounce, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            await uploadLock.WaitAsync(token);
            try
            {
                await backupService.UploadDatabaseAsync(token);
            }
            finally
            {
                uploadLock.Release();
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when a newer change is queued.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Automatic Google Drive sync failed.");
        }
    }
}
