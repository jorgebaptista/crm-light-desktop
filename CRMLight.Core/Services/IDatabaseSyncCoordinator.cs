using System.Threading.Tasks;

namespace CRMLight.Core.Services;

public interface IDatabaseSyncCoordinator
{
    Task NotifyDatabaseChangedAsync();
}
