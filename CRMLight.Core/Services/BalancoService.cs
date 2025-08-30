using CRMLight.Core.Data;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Core.Services;

public class BalancoService(AppDbContext context)
{
    public async Task<List<BalancoItem>> GetBalancoAnualAsync(int year)
    {
        var startDate = new DateTime(year, 1, 1);
        var endDate = new DateTime(year, 12, 31, 23, 59, 59);

        var socios = await context.Set<Socio>()
            .Where(s => s.DataAdesao.HasValue && s.DataAdesao.Value >= startDate && s.DataAdesao.Value <= endDate)
            .ToListAsync();

        var eventos = await context.Set<Evento>()
            .Include(e => e.EventoSocios)
                .ThenInclude(es => es.Socio)
            .Include(e => e.EventoClientes)
                .ThenInclude(ec => ec.Cliente)
            .Where(e => e.DataEvento >= startDate && e.DataEvento <= endDate)
            .ToListAsync();

        var balancoItems = new List<BalancoItem>();

        // Add member fee entries
        foreach (var socio in socios)
        {
            if (socio.ValorQuotas.HasValue)
            {
                balancoItems.Add(new BalancoItem
                {
                    DataEvento = socio.DataAdesao!.Value,
                    TipoEvento = $"Quota - {socio.NomeCompleto}",
                    Receitas = socio.ValorQuotas.Value,
                    Despesas = 0
                });
            }
        }

        // Add event entries
        foreach (var evento in eventos)
        {
            var totalReceitas =
                (evento.EventoSocios.Count * evento.PrecoSocio) +
                (evento.EventoClientes.Count * evento.PrecoCliente);

            balancoItems.Add(new BalancoItem
            {
                DataEvento = evento.DataEvento,
                TipoEvento = evento.TipoEvento,
                Receitas = totalReceitas,
                Despesas = 0 // For now, no expenses tracking
            });
        }

        return [.. balancoItems.OrderBy(b => b.DataEvento)];
    }
}

public class BalancoItem
{
    public DateTime DataEvento { get; set; }
    public string TipoEvento { get; set; } = string.Empty;
    public int Receitas { get; set; }
    public int Despesas { get; set; }
    public int Saldo => Receitas - Despesas;
}