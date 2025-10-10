using CRMLight.Core.Data;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace CRMLight.Core.Services;

public static class BalancoCategories
{
    public const string Events = "Events";
    public const string Equipment = "Equipment";
    public const string Receipts = "Receipts";
    public const string Quotas = "Quotas";
}

public static class BalancoItemSources
{
    public const string Receipt = "Receipt";
    public const string EventParticipant = "EventParticipant";
    public const string EventLancamento = "EventLancamento";
    public const string EquipmentSale = "EquipmentSale";
    public const string QuotaProjection = "QuotaProjection";
}

public class BalancoService
{
    private readonly AppDbContext _context;
    private readonly ILogger<BalancoService>? _logger;

    public BalancoService(AppDbContext context, ILogger<BalancoService>? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<BalancoItem>> GetBalancoAnualAsync(int year)
    {
        var startDate = new DateTime(year, 1, 1);
        var endDate = new DateTime(year, 12, 31, 23, 59, 59);
        _logger?.LogInformation("Building annual balance for {Year} ({Start}..{End})", year, startDate, endDate);

        var receiptsTask = _context.Receipts
            .Include(r => r.Socio)
            .Where(r => !r.IsVoided && r.IssueDate >= startDate && r.IssueDate <= endDate)
            .ToListAsync();

        var eventosTask = _context.Eventos
            .Include(e => e.EventoSocios)
                .ThenInclude(es => es.Socio)
            .Include(e => e.EventoClientes)
                .ThenInclude(ec => ec.Cliente)
            .Where(e => e.DataEvento >= startDate && e.DataEvento <= endDate)
            .ToListAsync();

        var lancamentosTask = _context.EventoLancamentos
            .Include(l => l.Evento)
            .Where(l => l.DataLancamento >= startDate && l.DataLancamento <= endDate)
            .ToListAsync();

        var salesTask = _context.EquipmentSales
            .Include(s => s.Item)
            .Include(s => s.Socio)
            .Include(s => s.Cliente)
            .Include(s => s.Evento)
            .Where(s => s.When >= startDate && s.When <= endDate)
            .ToListAsync();

        await Task.WhenAll(receiptsTask, eventosTask, lancamentosTask, salesTask);

        var balancoItems = new List<BalancoItem>();

        foreach (var receipt in receiptsTask.Result)
        {
            balancoItems.Add(new BalancoItem
            {
                SourceType = BalancoItemSources.Receipt,
                Categoria = BalancoCategories.Receipts,
                DataEvento = receipt.IssueDate,
                TipoEvento = $"Recibo {receipt.Number}",
                Receitas = receipt.AmountCents,
                SocioId = receipt.SocioId,
                SocioNome = receipt.Socio?.NomeCompleto,
                ReceiptId = receipt.ID,
                ReceiptNumber = receipt.Number,
                ReceiptReference = receipt.Reference,
                Detalhes = receipt.Reference,
                AttachmentUrl = receipt.FilePath,
                DriveFileId = receipt.DriveFileId
            });
        }

        foreach (var evento in eventosTask.Result)
        {
            var socioCount = evento.EventoSocios.Count;
            var clienteCount = evento.EventoClientes.Count;
            var totalReceitas = (socioCount * evento.PrecoSocio) + (clienteCount * evento.PrecoCliente);

            if (totalReceitas <= 0)
            {
                continue;
            }

            balancoItems.Add(new BalancoItem
            {
                SourceType = BalancoItemSources.EventParticipant,
                Categoria = BalancoCategories.Events,
                DataEvento = evento.DataEvento,
                TipoEvento = $"{evento.NomeEvento} · Participantes",
                EventoId = evento.ID,
                EventoNome = evento.NomeEvento,
                EventoTipo = evento.TipoEvento,
                Receitas = totalReceitas,
                IsProjection = true,
                ParticipantesSocios = socioCount,
                ParticipantesClientes = clienteCount,
                EventoPrecoSocio = evento.PrecoSocio,
                EventoPrecoCliente = evento.PrecoCliente
            });
        }

        foreach (var lancamento in lancamentosTask.Result)
        {
            balancoItems.Add(new BalancoItem
            {
                SourceType = BalancoItemSources.EventLancamento,
                Categoria = BalancoCategories.Events,
                DataEvento = lancamento.DataLancamento,
                TipoEvento = string.IsNullOrWhiteSpace(lancamento.Nome) ? lancamento.Evento.TipoEvento : lancamento.Nome,
                EventoId = lancamento.EventoId,
                EventoNome = lancamento.Evento.NomeEvento,
                EventoTipo = lancamento.Evento.TipoEvento,
                EventoLancamentoId = lancamento.ID,
                Detalhes = lancamento.Detalhes,
                Receitas = lancamento.Receita,
                Despesas = lancamento.Despesa
            });
        }

        foreach (var sale in salesTask.Result)
        {
            var amount = sale.Quantity * sale.UnitPriceCents;
            var buyerType = sale.SocioId.HasValue ? "Socio" : (sale.ClienteId.HasValue ? "Cliente" : string.Empty);
            var buyerName = sale.Socio?.NomeCompleto ?? sale.Cliente?.NomeCompleto ?? string.Empty;

            balancoItems.Add(new BalancoItem
            {
                SourceType = BalancoItemSources.EquipmentSale,
                Categoria = BalancoCategories.Equipment,
                DataEvento = sale.When,
                TipoEvento = sale.Item.Name,
                EquipmentSaleId = sale.ID,
                ItemName = sale.Item.Name,
                Quantity = sale.Quantity,
                UnitPriceCents = sale.UnitPriceCents,
                SocioId = sale.SocioId,
                SocioNome = sale.Socio?.NomeCompleto,
                ClienteId = sale.ClienteId,
                ClienteNome = sale.Cliente?.NomeCompleto,
                BuyerType = buyerType,
                BuyerName = buyerName,
                EventoId = sale.EventoId,
                EventoNome = sale.Evento?.NomeEvento,
                EventoTipo = sale.Evento?.TipoEvento,
                Detalhes = sale.Notes,
                Receitas = amount
            });
        }

        var ordered = balancoItems
            .OrderBy(b => b.DataEvento)
            .ThenBy(b => b.Categoria)
            .ThenBy(b => b.TipoEvento)
            .ToList();

        _logger?.LogInformation(
            "Built {Count} balance items for {Year} (Receipts={Receipts}, EventParticipants={Participants}, EventMovements={Lancamentos}, EquipmentSales={Sales})",
            ordered.Count,
            year,
            ordered.Count(i => i.SourceType == BalancoItemSources.Receipt),
            ordered.Count(i => i.SourceType == BalancoItemSources.EventParticipant),
            ordered.Count(i => i.SourceType == BalancoItemSources.EventLancamento),
            ordered.Count(i => i.SourceType == BalancoItemSources.EquipmentSale));

        return ordered;
    }
}

public class BalancoItem
{
    public DateTime DataEvento { get; set; }
    public string TipoEvento { get; set; } = string.Empty;
    public int Receitas { get; set; }
    public int Despesas { get; set; }
    public int Saldo => Receitas - Despesas;

    public string Categoria { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public bool IsProjection { get; set; }

    public int? EventoId { get; set; }
    public string? EventoNome { get; set; }
    public string? EventoTipo { get; set; }
    public int? EventoLancamentoId { get; set; }
    public int? ParticipantesSocios { get; set; }
    public int? ParticipantesClientes { get; set; }
    public int? EventoPrecoSocio { get; set; }
    public int? EventoPrecoCliente { get; set; }

    public int? SocioId { get; set; }
    public string? SocioNome { get; set; }
    public int? ClienteId { get; set; }
    public string? ClienteNome { get; set; }

    public int? EquipmentSaleId { get; set; }
    public string? ItemName { get; set; }
    public int? Quantity { get; set; }
    public int? UnitPriceCents { get; set; }
    public string? BuyerType { get; set; }
    public string? BuyerName { get; set; }

    public int? ReceiptId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? ReceiptReference { get; set; }

    public string? Detalhes { get; set; }
    public string? AttachmentUrl { get; set; }
    public string? DriveFileId { get; set; }
}
