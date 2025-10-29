using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Utils;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

/// <summary>
/// Service for renewing member (Person with Status=Socio) quotas.
/// Updated to work with unified Person model instead of legacy Socio entity.
/// </summary>
public class SocioRenewalService
{
    private readonly IGenericRepository<Person> _personRepo;
    private readonly IGenericRepository<Socio> _legacySocioRepo; // LEGACY: Kept for migration period
    private readonly ILogger<SocioRenewalService>? _logger;

    public SocioRenewalService(
        IGenericRepository<Person> personRepo,
        IGenericRepository<Socio> legacySocioRepo,
        ILogger<SocioRenewalService>? logger = null)
    {
        _personRepo = personRepo;
        _legacySocioRepo = legacySocioRepo;
        _logger = logger;
    }

    // ==================== NEW: Person-based Renewal ====================

    /// <summary>
    /// Renews a Person's membership (must have Status = Socio).
    /// Extends DataVencimentoQuotas by one quota period from the later of (current due date, today).
    /// </summary>
    public async Task<(Person person, DateTime? newDueDate)> RenewPersonAsync(Person person, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(person);

        if (person.Status != PersonStatus.Socio)
        {
            throw new InvalidOperationException($"Cannot renew person {person.ID}: Status is {person.Status}, must be Socio");
        }

        if (person.TipoQuota == null)
        {
            throw new InvalidOperationException($"Cannot renew person {person.ID}: TipoQuota is not set");
        }

        var baseDate = person.DataVencimentoQuotas.HasValue && person.DataVencimentoQuotas.Value.Date > now.Date
            ? person.DataVencimentoQuotas.Value
            : now;

        var newDue = DateUtils.CalculateQuotaDueDate(baseDate, person.TipoQuota.Value);

        _logger?.LogInformation(
            "Renewing membership for person {PersonId} ({Name}) - PrevDue: {PrevDue}, BaseDate: {BaseDate}, NewDue: {NewDue}, TipoQuota: {TipoQuota}",
            person.ID, person.NomeCompleto, person.DataVencimentoQuotas, baseDate, newDue, person.TipoQuota);

        person.DataVencimentoQuotas = newDue;
        person.ModifiedUtc = DateTime.UtcNow;

        // If person was Inactive, reactivate them to Socio status
        if (person.Status == PersonStatus.Inactive)
        {
            person.Status = PersonStatus.Socio;
            person.DataSuspensao = null;
            _logger?.LogInformation("Reactivated person {PersonId} ({Name}) from Inactive to Socio", person.ID, person.NomeCompleto);
        }

        await _personRepo.UpdateAsync(person);

        return (person, newDue);
    }

    // ==================== LEGACY: Socio-based Renewal (Deprecated) ====================

    /// <summary>
    /// LEGACY: Renews a Socio entity.
    /// This method is deprecated and will be removed after migration to Person model is complete.
    /// Use RenewPersonAsync instead.
    /// </summary>
    [Obsolete("Use RenewPersonAsync instead. This method works with legacy Socio entities.")]
    public async Task<(Socio socio, DateTime? newDueDate)> RenewAsync(Socio socio, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(socio);

        var baseDate = socio.DataVencimentoQuotas.HasValue && socio.DataVencimentoQuotas.Value.Date > now.Date
            ? socio.DataVencimentoQuotas.Value
            : now;

        var newDue = DateUtils.CalculateQuotaDueDate(baseDate, socio.TipoQuota);

        _logger?.LogInformation(
            "Renewing membership for socio {SocioId} - PrevDue: {PrevDue}, BaseDate: {BaseDate}, NewDue: {NewDue}, TipoQuota: {TipoQuota}",
            socio.ID, socio.DataVencimentoQuotas, baseDate, newDue, socio.TipoQuota);

        socio.DataVencimentoQuotas = newDue;
        await _legacySocioRepo.UpdateAsync(socio);

        return (socio, newDue);
    }
}

