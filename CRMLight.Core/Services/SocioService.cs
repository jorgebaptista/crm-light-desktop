using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Utils;

namespace CRMLight.Core.Services;

public class SocioService(IGenericRepository<Socio> repository) : CrudService<Socio>(repository)
{
    public Task<List<Socio>> GetAllSociosAsync() => GetAllAsync();

    public Task<Socio?> GetSocioByIdAsync(int id) => GetByIdAsync(id);

    public Task<Socio?> GetSocioByIdUntrackedAsync(int id) => Repo.GetByIdUntrackedAsync(id);

    public Task<Socio> AddSocioAsync(Socio socio) => AddAsync(socio);

    public Task<(Socio socio, bool wasUpdated)> UpdateSocioAsync(Socio socio) => UpdateAsync(socio);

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