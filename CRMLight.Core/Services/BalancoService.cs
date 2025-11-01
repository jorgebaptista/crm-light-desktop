using CRMLight.Core.Data;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

public static class BalancoCategories
{
    public const string Events = "Events";
    public const string Equipment = "Equipment";
    public const string Quotas = "Quotas";
    public const string ManualTransactions = "ManualTransactions";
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
public class BalancoService(TransactionService transactionService, AppDbContext context, ILogger<BalancoService>? logger = null)
{
    private readonly TransactionService _transactionService = transactionService;
    private readonly AppDbContext _context = context;
    private readonly ILogger<BalancoService>? _logger = logger;

    /// <summary>
    /// Gets the opening balance for a specific year (if configured).
    /// Returns 0 if no opening balance is set.
    /// </summary>
    public async Task<int> GetOpeningBalanceAsync(int year)
    {
        var opening = await _context.Set<OpeningBalance>()
            .AsNoTracking()
            .FirstOrDefaultAsync(ob => ob.Year == year);

        return opening?.BalanceCents ?? 0;
    }

    /// <summary>
    /// Gets balance items for a specific year by reading from the Transaction table.
    /// Returns items with running balance calculated chronologically.
    /// </summary>
    public async Task<List<BalancoItem>> GetBalancoAnualAsync(int year)
    {
        _logger?.LogInformation("Building annual balance for year {Year}", year);

        // Get opening balance for the year
        int runningBalanceCents = await GetOpeningBalanceAsync(year);
        _logger?.LogInformation("Opening balance for {Year}: {Balance} cents", year, runningBalanceCents);

        var transactions = await _transactionService.GetTransactionsForYearAsync(year);

        // Sort chronologically FIRST (oldest to newest) for running balance calculation
        var sortedTransactions = transactions
            .OrderBy(t => t.TransactionDate)
            .ThenBy(t => t.CreatedUtc)
            .ThenBy(t => t.ID)
            .ToList();

        var balancoItems = new List<BalancoItem>();

        foreach (var t in sortedTransactions)
        {
            var item = new BalancoItem
            {
                TransactionId = t.ID,
                SourceType = BalancoItemSources.Transaction,
                Categoria = MapTransactionTypeToCategory(t.Type),
                TransactionType = t.Type,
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

                // Actor information (Person)
                PersonId = t.PersonId,
                PersonNome = t.Person?.NomeCompleto,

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
            };

            // Calculate running balance (like a bank statement)
            runningBalanceCents += item.Saldo;
            item.RunningBalanceCents = runningBalanceCents;

            balancoItems.Add(item);
        }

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
    /// Gets balance items for a specific date range by reading from the Transaction table.
    /// Returns items with running balance calculated chronologically.
    /// </summary>
    public async Task<List<BalancoItem>> GetBalancoByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        _logger?.LogInformation("Building balance for date range {StartDate} to {EndDate}", startDate, endDate);

        // Get opening balance (from the day before start date)
        int runningBalanceCents = await GetOpeningBalanceForDateAsync(startDate);
        _logger?.LogInformation("Opening balance for {StartDate}: {Balance} cents", startDate, runningBalanceCents);

        var transactions = await _transactionService.GetTransactionsByDateRangeAsync(startDate, endDate);

        // Sort chronologically FIRST (oldest to newest) for running balance calculation
        var sortedTransactions = transactions
            .OrderBy(t => t.TransactionDate)
            .ThenBy(t => t.CreatedUtc)
            .ThenBy(t => t.ID)
            .ToList();

        var balancoItems = new List<BalancoItem>();

        foreach (var t in sortedTransactions)
        {
            var item = new BalancoItem
            {
                TransactionId = t.ID,
                SourceType = BalancoItemSources.Transaction,
                Categoria = MapTransactionTypeToCategory(t.Type),
                TransactionType = t.Type,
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

                // Actor information (Person)
                PersonId = t.PersonId,
                PersonNome = t.Person?.NomeCompleto,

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
            };

            // Calculate running balance (like a bank statement)
            runningBalanceCents += item.Saldo;
            item.RunningBalanceCents = runningBalanceCents;

            balancoItems.Add(item);
        }

        _logger?.LogInformation(
            "Built {Count} balance items for date range (Income={Income}, Expense={Expense}, Net={Net})",
            balancoItems.Count,
            balancoItems.Sum(b => b.Receitas),
            balancoItems.Sum(b => b.Despesas),
            balancoItems.Sum(b => b.Saldo));

        return balancoItems;
    }

    /// <summary>
    /// Gets the opening balance for a specific date by calculating all transactions before that date.
    /// This allows for accurate running balance when viewing date ranges.
    /// </summary>
    private async Task<int> GetOpeningBalanceForDateAsync(DateTime date)
    {
        // Get all transactions before the start date
        var transactionsBefore = await _transactionService.GetTransactionsByDateRangeAsync(
            new DateTime(2000, 1, 1), // Far past date
            date.AddDays(-1));

        return transactionsBefore.Sum(t => t.IncomeCents - t.ExpenseCents);
    }

    /// <summary>
    /// Maps a TransactionType to a balance category for filtering.
    /// </summary>
    private static string MapTransactionTypeToCategory(TransactionType type)
    {
        return type switch
        {
            TransactionType.Receipt => BalancoCategories.Quotas, // Legacy - should not be used anymore
            TransactionType.QuotaPayment => BalancoCategories.Quotas,
            TransactionType.EventPayment => BalancoCategories.Events,
            TransactionType.EventExpense => BalancoCategories.Events,
            TransactionType.EventIncome => BalancoCategories.Events,
            TransactionType.EquipmentSale => BalancoCategories.Equipment,
            TransactionType.EquipmentPurchase => BalancoCategories.Equipment,
            TransactionType.InitialBalance => BalancoCategories.ManualTransactions,
            TransactionType.CashDeposit => BalancoCategories.ManualTransactions,
            TransactionType.CashWithdrawal => BalancoCategories.ManualTransactions,
            TransactionType.BankTransfer => BalancoCategories.ManualTransactions,
            TransactionType.Correction => BalancoCategories.ManualTransactions,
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

    /// <summary>
    /// Running balance at this transaction (like a bank statement).
    /// Shows total balance after this transaction was applied.
    /// </summary>
    public int RunningBalanceCents { get; set; }

    // Classification
    public string Categoria { get; set; } = string.Empty;
    public TransactionType TransactionType { get; set; }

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

    // Actor information (Person)
    public int? PersonId { get; set; }

    public string? PersonNome { get; set; }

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
}