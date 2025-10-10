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
    public const string Other = "Other";
}

public static class BalancoItemSources
{
    public const string Transaction = "Transaction";
}

/// <summary>
/// Service for generating balance/financial reports from the Transaction table.
/// This is now a read-only reporting service - all data comes from Transactions.
/// </summary>
public class BalancoService
{
    private readonly TransactionService _transactionService;
    private readonly ILogger<BalancoService>? _logger;

    public BalancoService(TransactionService transactionService, ILogger<BalancoService>? logger = null)
    {
        _transactionService = transactionService;
        _logger = logger;
    }

    /// <summary>
    /// Gets balance items for a specific year by reading from the Transaction table.
    /// </summary>
    public async Task<List<BalancoItem>> GetBalancoAnualAsync(int year)
    {
        _logger?.LogInformation("Building annual balance for year {Year}", year);

        var transactions = await _transactionService.GetTransactionsForYearAsync(year);

        var balancoItems = transactions.Select(t => new BalancoItem
        {
            TransactionId = t.ID,
            SourceType = BalancoItemSources.Transaction,
            Categoria = MapTransactionTypeToCategory(t.Type),
            DataEvento = t.TransactionDate,
            TipoEvento = t.Description,
            Receitas = t.IncomeCents,
            Despesas = t.ExpenseCents,
            IsProjection = t.IsProjected,

            // Source entity links
            EventoId = t.EventoId,
            EventoNome = t.Evento?.NomeEvento,
            EventoTipo = t.Evento?.TipoEvento,
            EventoLancamentoId = t.EventoLancamentoId,
            EquipmentSaleId = t.EquipmentSaleId,
            ReceiptId = t.ReceiptId,
            ReceiptNumber = t.Receipt?.Number,
            ReceiptReference = t.Receipt?.Reference,

            // Actor information
            SocioId = t.SocioId,
            SocioNome = t.Socio?.NomeCompleto,
            ClienteId = t.ClienteId,
            ClienteNome = t.Cliente?.NomeCompleto,

            // Details
            Detalhes = t.Notes,
            PaymentMethod = t.PaymentMethod,
            ExternalReference = t.ExternalReference,

            // Attachments
            AttachmentCount = t.Attachments.Count,
            AttachmentUrl = t.Attachments.FirstOrDefault()?.FilePath,
            DriveFileId = t.Attachments.FirstOrDefault()?.DriveFileId,

            // Equipment sale details (if applicable)
            ItemName = t.EquipmentSale?.Item?.Name,
            Quantity = t.EquipmentSale?.Quantity,
            UnitPriceCents = t.EquipmentSale?.UnitPriceCents
        }).ToList();

        _logger?.LogInformation(
            "Built {Count} balance items for {Year} (Income={Income}, Expense={Expense}, Net={Net})",
            balancoItems.Count,
            year,
            balancoItems.Sum(b => b.Receitas),
            balancoItems.Sum(b => b.Despesas),
            balancoItems.Sum(b => b.Saldo));

        return balancoItems;
    }

    /// <summary>
    /// Maps a TransactionType to a balance category for filtering.
    /// </summary>
    private string MapTransactionTypeToCategory(TransactionType type)
    {
        return type switch
        {
            TransactionType.Receipt => BalancoCategories.Receipts,
            TransactionType.QuotaPayment => BalancoCategories.Quotas,
            TransactionType.EventPayment => BalancoCategories.Events,
            TransactionType.EventExpense => BalancoCategories.Events,
            TransactionType.EventIncome => BalancoCategories.Events,
            TransactionType.EquipmentSale => BalancoCategories.Equipment,
            TransactionType.EquipmentPurchase => BalancoCategories.Equipment,
            _ => BalancoCategories.Other
        };
    }
}

/// <summary>
/// View model for displaying a single balance/financial item in reports.
/// This is now a read-only projection from the Transaction table.
/// </summary>
public class BalancoItem
{
    // Core transaction data
    public int? TransactionId { get; set; }
    public DateTime DataEvento { get; set; }
    public string TipoEvento { get; set; } = string.Empty;
    public int Receitas { get; set; }
    public int Despesas { get; set; }
    public int Saldo => Receitas - Despesas;

    // Classification
    public string Categoria { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public bool IsProjection { get; set; }

    // Source entity links
    public int? EventoId { get; set; }
    public string? EventoNome { get; set; }
    public string? EventoTipo { get; set; }
    public int? EventoLancamentoId { get; set; }
    public int? EquipmentSaleId { get; set; }
    public int? ReceiptId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? ReceiptReference { get; set; }

    // Actor information
    public int? SocioId { get; set; }
    public string? SocioNome { get; set; }
    public int? ClienteId { get; set; }
    public string? ClienteNome { get; set; }

    // Equipment sale details
    public string? ItemName { get; set; }
    public int? Quantity { get; set; }
    public int? UnitPriceCents { get; set; }

    // Additional details
    public string? Detalhes { get; set; }
    public string? PaymentMethod { get; set; }
    public string? ExternalReference { get; set; }

    // Attachment information
    public int AttachmentCount { get; set; }
    public string? AttachmentUrl { get; set; }
    public string? DriveFileId { get; set; }

    // Legacy fields (kept for backward compatibility, may be removed later)
    public int? ParticipantesSocios { get; set; }
    public int? ParticipantesClientes { get; set; }
    public int? EventoPrecoSocio { get; set; }
    public int? EventoPrecoCliente { get; set; }
    public string? BuyerType { get; set; }
    public string? BuyerName { get; set; }
}
