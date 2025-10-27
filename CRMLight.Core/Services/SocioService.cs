using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Utils;

namespace CRMLight.Core.Services;

/// <summary>
/// Service for managing Socio (member) entities in the CRM system.
/// Provides CRUD operations and quota management functionality.
/// </summary>
public class SocioService(IGenericRepository<Socio> repository) : CrudService<Socio>(repository)
{
    /// <summary>
    /// Retrieves all active socios from the database
    /// </summary>
    /// <returns>A list of all socios</returns>
    public Task<List<Socio>> GetAllSociosAsync() => GetAllAsync();

    /// <summary>
    /// Retrieves a specific socio by their unique identifier
    /// </summary>
    /// <param name="id">The unique identifier of the socio</param>
    /// <returns>The socio if found, otherwise null</returns>
    public Task<Socio?> GetSocioByIdAsync(int id) => GetByIdAsync(id);

    /// <summary>
    /// Retrieves a specific socio by their unique identifier without tracking changes.
    /// Use this for read-only operations to improve performance.
    /// </summary>
    /// <param name="id">The unique identifier of the socio</param>
    /// <returns>The untracked socio if found, otherwise null</returns>
    public Task<Socio?> GetSocioByIdUntrackedAsync(int id) => Repo.GetByIdUntrackedAsync(id);

    /// <summary>
    /// Adds a new socio to the database
    /// </summary>
    /// <param name="socio">The socio entity to add</param>
    /// <returns>The added socio with generated ID</returns>
    public Task<Socio> AddSocioAsync(Socio socio) => AddAsync(socio);

    /// <summary>
    /// Updates an existing socio in the database
    /// </summary>
    /// <param name="socio">The socio entity with updated values</param>
    /// <returns>A tuple containing the updated socio and a flag indicating if changes were saved</returns>
    public Task<(Socio socio, bool wasUpdated)> UpdateSocioAsync(Socio socio) => UpdateAsync(socio);

    /// <summary>
    /// Soft-deletes a socio by marking them as deleted (sets IsDeleted flag)
    /// </summary>
    /// <param name="id">The unique identifier of the socio to delete</param>
    /// <returns>The deleted socio if found, otherwise null</returns>
    public Task<Socio?> DeleteSocioAsync(int id) => DeleteAsync(id);

    /// <summary>
    /// Rolls back a socio's membership due date by the specified quota type period.
    /// If the resulting date is in the past, sets the due date to null.
    /// </summary>
    /// <param name="socio">The socio to roll back</param>
    /// <param name="quotaType">The quota type period to roll back (defaults to socio's current type)</param>
    /// <returns>The new due date after rollback, or null if it would be in the past</returns>
    public static DateTime? RollbackQuotaPeriod(Socio socio, TipoQuota? quotaType = null)
    {
        if (!socio.DataVencimentoQuotas.HasValue)
            return null;

        var typeToRollback = quotaType ?? socio.TipoQuota;
        var months = typeToRollback.GetMonths();
        var newDue = socio.DataVencimentoQuotas.Value.AddMonths(-months);

        return newDue.Date < DateTime.Today ? null : newDue;
    }

    /// <summary>
    /// Rolls back a socio's membership and updates the database.
    /// </summary>
    /// <param name="socio">The socio to roll back</param>
    /// <param name="quotaType">The quota type period to roll back (defaults to socio's current type)</param>
    /// <returns>The updated socio with the new due date</returns>
    public async Task<Socio> RollbackQuotaPeriodAndSaveAsync(Socio socio, TipoQuota? quotaType = null)
    {
        socio.DataVencimentoQuotas = RollbackQuotaPeriod(socio, quotaType);
        await UpdateSocioAsync(socio);
        return socio;
    }
}