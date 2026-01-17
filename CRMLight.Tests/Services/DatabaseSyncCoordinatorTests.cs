using CRMLight.Services.GoogleDrive;
using Microsoft.Extensions.Logging.Abstractions;

namespace CRMLight.Tests.Services;

public class DatabaseSyncCoordinatorTests
{
    // Use reasonable debounce - main reliability comes from TaskCompletionSource signaling
    private const int DebounceMs = 50;

    [Fact]
    public async Task NotifyDatabaseChangedAsync_NotConnected_DoesNotTriggerUpload()
    {
        var backup = new FakeCloudBackupService { IsConnected = false };
        var coordinator = new DatabaseSyncCoordinator(backup, NullLogger<DatabaseSyncCoordinator>.Instance, TimeSpan.FromMilliseconds(DebounceMs));

        await coordinator.NotifyDatabaseChangedAsync();

        // Wait longer than debounce period
        await Task.Delay(DebounceMs * 4);

        Assert.Equal(0, backup.UploadCallCount);
    }

    [Fact]
    public async Task NotifyDatabaseChangedAsync_DebouncesRapidCalls()
    {
        var backup = new FakeCloudBackupService { IsConnected = true };
        var coordinator = new DatabaseSyncCoordinator(backup, NullLogger<DatabaseSyncCoordinator>.Instance, TimeSpan.FromMilliseconds(DebounceMs));

        // Fire 3 rapid calls - only the last should trigger upload
        await coordinator.NotifyDatabaseChangedAsync();
        await coordinator.NotifyDatabaseChangedAsync();
        await coordinator.NotifyDatabaseChangedAsync();

        // Wait for upload signal with timeout
        var completed = await backup.WaitForUploadAsync(TimeSpan.FromSeconds(2));

        Assert.True(completed, "Upload should have been triggered");
        Assert.Equal(1, backup.UploadCallCount);
    }

    [Fact]
    public async Task NotifyDatabaseChangedAsync_SequentialBatchesTriggerMultipleUploads()
    {
        var backup = new FakeCloudBackupService { IsConnected = true };
        var coordinator = new DatabaseSyncCoordinator(backup, NullLogger<DatabaseSyncCoordinator>.Instance, TimeSpan.FromMilliseconds(DebounceMs));

        // First batch
        await coordinator.NotifyDatabaseChangedAsync();
        var first = await backup.WaitForUploadAsync(TimeSpan.FromSeconds(2));
        Assert.True(first, "First upload should have been triggered");

        // Reset for second batch
        backup.ResetUploadSignal();

        // Second batch (after first completed)
        await coordinator.NotifyDatabaseChangedAsync();
        var second = await backup.WaitForUploadAsync(TimeSpan.FromSeconds(2));
        Assert.True(second, "Second upload should have been triggered");

        Assert.Equal(2, backup.UploadCallCount);
    }

    private sealed class FakeCloudBackupService : ICloudBackupService
    {
        private TaskCompletionSource _uploadTcs = new();

        public bool IsConnected { get; set; }
        public bool IsSyncInProgress { get; set; }
        public DateTimeOffset? LastSuccessfulSync { get; set; }
        public CloudBackupStatus CurrentStatus { get; private set; } = CloudBackupStatus.Disconnected();
        public DateTimeOffset? LastStartupRestoreUtc { get; } = null;
        public string? ConnectedEmail => null;
        public int UploadCallCount { get; private set; }

        public event EventHandler? StatusChanged
        { add { } remove { } }

        /// <summary>
        /// Wait for UploadDatabaseAsync to be called, with timeout.
        /// </summary>
        public async Task<bool> WaitForUploadAsync(TimeSpan timeout)
        {
            var timeoutTask = Task.Delay(timeout);
            var completedTask = await Task.WhenAny(_uploadTcs.Task, timeoutTask);
            return completedTask == _uploadTcs.Task;
        }

        /// <summary>
        /// Reset the signal for a new batch test.
        /// </summary>
        public void ResetUploadSignal()
        {
            _uploadTcs = new TaskCompletionSource();
        }

        public Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            IsConnected = false;
            return Task.CompletedTask;
        }

        public Task<DateTimeOffset?> GetRemoteLastModifiedAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<DateTimeOffset?>(null);

        public Task<bool> CheckRemoteForNewerCopyAsync(bool force = false, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public CloudBackupConflictInfo? GetPendingConflict() => null;

        public Task ResolveConflictOverwriteRemoteAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ResolveConflictReplaceLocalAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ResolveConflictKeepBothAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<string> ExportLocalCopyAsync(CancellationToken cancellationToken = default) => Task.FromResult(string.Empty);

        public Task ForceRelinkAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RestoreFromCloudAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ResetSyncStateAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UploadDatabaseAsync(CancellationToken cancellationToken = default)
        {
            UploadCallCount++;
            _uploadTcs.TrySetResult();
            return Task.CompletedTask;
        }

        public CloudBackupConfiguration GetConfiguration() => new("CRMLight.db", CloudBackupFileLocation.MyDrive, 10, false, 60);
    }
}
