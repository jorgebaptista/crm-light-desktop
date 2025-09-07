using System.Threading;
using System.Threading.Tasks;
using CRMLight.Core.Services;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CRMLight.Services.GoogleDrive;

public class DriveSyncSaveChangesInterceptor(IDatabaseSyncCoordinator coordinator) : SaveChangesInterceptor
{
    private readonly IDatabaseSyncCoordinator _coordinator = coordinator;

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        _ = _coordinator.NotifyDatabaseChangedAsync();
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        _ = _coordinator.NotifyDatabaseChangedAsync();
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }
}
