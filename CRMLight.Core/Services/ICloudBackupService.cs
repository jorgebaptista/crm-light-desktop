using System;
using System.Threading;
using System.Threading.Tasks;

namespace CRMLight.Core.Services;

public interface ICloudBackupService
{
    bool IsConnected { get; }
    bool IsSyncInProgress { get; }
    DateTimeOffset? LastSuccessfulSync { get; }

    event EventHandler? StatusChanged;

    Task<bool> ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    Task UploadDatabaseAsync(CancellationToken cancellationToken = default);
    Task<DateTimeOffset?> GetRemoteLastModifiedAsync(CancellationToken cancellationToken = default);
}
