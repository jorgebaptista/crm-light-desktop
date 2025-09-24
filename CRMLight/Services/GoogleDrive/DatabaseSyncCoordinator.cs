using System;
using System.Threading;
using System.Threading.Tasks;
using CRMLight.Core.Services;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services.GoogleDrive;

public class DatabaseSyncCoordinator : IDatabaseSyncCoordinator
{
    private readonly ICloudBackupService backupService;
    private readonly ILogger<DatabaseSyncCoordinator> logger;
    private readonly TimeSpan debounce;
    private readonly object gate = new();
    private CancellationTokenSource? debounceCts;
    private readonly SemaphoreSlim uploadLock = new(1, 1);

    public DatabaseSyncCoordinator(ICloudBackupService backupService, ILogger<DatabaseSyncCoordinator> logger)
        : this(backupService, logger, TimeSpan.FromSeconds(3))
    {
    }

    public DatabaseSyncCoordinator(ICloudBackupService backupService, ILogger<DatabaseSyncCoordinator> logger, TimeSpan debounceInterval)
    {
        this.backupService = backupService;
        this.logger = logger;
        debounce = debounceInterval;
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
