using System;
using System.Threading;
using System.Threading.Tasks;
using CRMLight.Core.Services;
using CRMLight.Services.GoogleDrive;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CRMLight.Tests.Services;

public class DatabaseSyncCoordinatorTests
{
    [Fact]
    public async Task NotifyDatabaseChangedAsync_NotConnected_DoesNotTriggerUpload()
    {
        var backup = new FakeCloudBackupService { IsConnected = false };
        var coordinator = new DatabaseSyncCoordinator(backup, NullLogger<DatabaseSyncCoordinator>.Instance, TimeSpan.FromMilliseconds(50));

        await coordinator.NotifyDatabaseChangedAsync();
        await Task.Delay(150);

        Assert.Equal(0, backup.UploadCallCount);
    }

    [Fact]
    public async Task NotifyDatabaseChangedAsync_DebouncesRapidCalls()
    {
        var backup = new FakeCloudBackupService { IsConnected = true };
        var coordinator = new DatabaseSyncCoordinator(backup, NullLogger<DatabaseSyncCoordinator>.Instance, TimeSpan.FromMilliseconds(50));

        await coordinator.NotifyDatabaseChangedAsync();
        await coordinator.NotifyDatabaseChangedAsync();
        await coordinator.NotifyDatabaseChangedAsync();

        await Task.Delay(200);

        Assert.Equal(1, backup.UploadCallCount);
    }

    [Fact]
    public async Task NotifyDatabaseChangedAsync_SequentialBatchesTriggerMultipleUploads()
    {
        var backup = new FakeCloudBackupService { IsConnected = true };
        var coordinator = new DatabaseSyncCoordinator(backup, NullLogger<DatabaseSyncCoordinator>.Instance, TimeSpan.FromMilliseconds(50));

        await coordinator.NotifyDatabaseChangedAsync();
        await Task.Delay(200);

        await coordinator.NotifyDatabaseChangedAsync();
        await Task.Delay(200);

        Assert.Equal(2, backup.UploadCallCount);
    }

    private sealed class FakeCloudBackupService : ICloudBackupService
    {
        public bool IsConnected { get; set; }
        public bool IsSyncInProgress { get; set; }
        public DateTimeOffset? LastSuccessfulSync { get; set; }
        public int UploadCallCount { get; private set; }

        public event EventHandler? StatusChanged { add { } remove { } }

        public Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            IsConnected = false;
            return Task.CompletedTask;
        }

        public Task<DateTimeOffset?> GetRemoteLastModifiedAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<DateTimeOffset?>(null);

        public async Task UploadDatabaseAsync(CancellationToken cancellationToken = default)
        {
            UploadCallCount++;
            await Task.Delay(10, cancellationToken);
        }
    }
}
