using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Utils;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

public class SocioRenewalService
{
    private readonly IGenericRepository<Socio> _repo;
    private readonly ILogger<SocioRenewalService>? _logger;

    public SocioRenewalService(IGenericRepository<Socio> repo, ILogger<SocioRenewalService>? logger = null)
    {
        _repo = repo;
        _logger = logger;
    }

    public async Task<(Socio socio, DateTime? newDueDate)> RenewAsync(Socio socio, DateTime now)
    {
        if (socio is null) throw new ArgumentNullException(nameof(socio));

        var baseDate = socio.DataVencimentoQuotas.HasValue && socio.DataVencimentoQuotas.Value.Date > now.Date
            ? socio.DataVencimentoQuotas.Value
            : now;

        var newDue = DateUtils.CalculateQuotaDueDate(baseDate, socio.TipoQuota);

        _logger?.LogInformation(
            "Renewing membership for socio {SocioId} - PrevDue: {PrevDue}, BaseDate: {BaseDate}, NewDue: {NewDue}, TipoQuota: {TipoQuota}",
            socio.ID, socio.DataVencimentoQuotas, baseDate, newDue, socio.TipoQuota);

        socio.DataVencimentoQuotas = newDue;
        await _repo.UpdateAsync(socio);

        return (socio, newDue);
    }
}

