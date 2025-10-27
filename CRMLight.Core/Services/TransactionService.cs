using CRMLight.Core.Data;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

/// <summary>
/// Service for managing financial transactions.
/// This is the core service for recording all income and expenses in the system.
/// </summary>
public class TransactionService
{
    private readonly AppDbContext _context;
    private readonly ILogger<TransactionService>? _logger;

    public TransactionService(AppDbContext context, ILogger<TransactionService>? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Gets all transactions for a specific year, ordered by date.
    /// </summary>
    public async Task<List<Transaction>> GetTransactionsForYearAsync(int year)
    {
        var startDate = new DateTime(year, 1, 1);
        var endDate = new DateTime(year, 12, 31, 23, 59, 59);

        _logger?.LogInformation("Fetching transactions for year {Year} ({Start} to {End})", year, startDate, endDate);

        var transactions = await _context.Transactions
            .Include(t => t.Receipt)
                .ThenInclude(r => r!.Socio)
            .Include(t => t.EventoLancamento)
                .ThenInclude(el => el!.Evento)
            .Include(t => t.EquipmentSale)
                .ThenInclude(es => es!.Item)
            .Include(t => t.Evento)
            .Include(t => t.Socio)
            .Include(t => t.Cliente)
            .Include(t => t.Attachments)
            .Where(t => t.TransactionDate >= startDate && t.TransactionDate <= endDate && !t.IsVoided)
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedUtc)
            .ThenBy(t => t.Type)
            .ToListAsync();

        _logger?.LogInformation("Found {Count} transactions for {Year}", transactions.Count, year);
        return transactions;
    }

    /// <summary>
    /// Gets all transactions within a date range.
    /// </summary>
    public async Task<List<Transaction>> GetTransactionsByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        _logger?.LogInformation("Fetching transactions from {Start} to {End}", startDate, endDate);

        return await _context.Transactions
            .Include(t => t.Receipt)
                .ThenInclude(r => r!.Socio)
            .Include(t => t.EventoLancamento)
                .ThenInclude(el => el!.Evento)
            .Include(t => t.EquipmentSale)
                .ThenInclude(es => es!.Item)
            .Include(t => t.Evento)
            .Include(t => t.Socio)
            .Include(t => t.Cliente)
            .Include(t => t.Attachments)
            .Where(t => t.TransactionDate >= startDate && t.TransactionDate <= endDate && !t.IsVoided)
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedUtc)
            .ThenBy(t => t.Type)
            .ToListAsync();
    }

    /// <summary>
    /// Gets a single transaction by ID with all related data.
    /// </summary>
    public async Task<Transaction?> GetTransactionByIdAsync(int id)
    {
        return await _context.Transactions
            .Include(t => t.Receipt)
                .ThenInclude(r => r!.Socio)
            .Include(t => t.EventoLancamento)
                .ThenInclude(el => el!.Evento)
            .Include(t => t.EquipmentSale)
                .ThenInclude(es => es!.Item)
            .Include(t => t.Evento)
            .Include(t => t.Socio)
            .Include(t => t.Cliente)
            .Include(t => t.Attachments)
            .FirstOrDefaultAsync(t => t.ID == id);
    }

    /// <summary>
    /// Creates a new transaction record.
    /// </summary>
    public async Task<Transaction> CreateTransactionAsync(Transaction transaction)
    {
        ValidateTransaction(transaction);

        transaction.CreatedUtc = DateTime.UtcNow;
        transaction.ModifiedUtc = null;

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();

        _logger?.LogInformation(
            "Created transaction ID={Id}, Type={Type}, Date={Date}, Income={Income}, Expense={Expense}, Description={Description}",
            transaction.ID,
            transaction.Type,
            transaction.TransactionDate,
            transaction.IncomeCents,
            transaction.ExpenseCents,
            transaction.Description);

        return transaction;
    }

    /// <summary>
    /// Updates an existing transaction record.
    /// </summary>
    public async Task<Transaction> UpdateTransactionAsync(Transaction transaction)
    {
        ValidateTransaction(transaction);

        var existing = await _context.Transactions.FindAsync(transaction.ID);
        if (existing == null)
        {
            throw new InvalidOperationException($"Transaction with ID {transaction.ID} not found");
        }

        transaction.ModifiedUtc = DateTime.UtcNow;

        _context.Entry(existing).CurrentValues.SetValues(transaction);
        await _context.SaveChangesAsync();

        _logger?.LogInformation(
            "Updated transaction ID={Id}, Type={Type}, Date={Date}, Income={Income}, Expense={Expense}",
            transaction.ID,
            transaction.Type,
            transaction.TransactionDate,
            transaction.IncomeCents,
            transaction.ExpenseCents);

        return transaction;
    }

    /// <summary>
    /// Deletes a transaction and all its attachments.
    /// </summary>
    public async Task DeleteTransactionAsync(int id)
    {
        var transaction = await _context.Transactions
            .Include(t => t.Attachments)
            .FirstOrDefaultAsync(t => t.ID == id);

        if (transaction == null)
        {
            throw new InvalidOperationException($"Transaction with ID {id} not found");
        }

        _context.Transactions.Remove(transaction);
        await _context.SaveChangesAsync();

        _logger?.LogWarning("Deleted transaction ID={Id}, Type={Type}, Description={Description}",
            id, transaction.Type, transaction.Description);
    }

    /// <summary>
    /// Voids a transaction with a reason. Voided transactions remain in the database but are excluded from financial calculations.
    /// </summary>
    /// <param name="transactionId">The ID of the transaction to void.</param>
    /// <param name="reason">The reason for voiding the transaction.</param>
    /// <returns>True if the transaction was voided, false if it was already voided or not found.</returns>
    public async Task<bool> VoidTransactionAsync(int transactionId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Void reason is required", nameof(reason));
        }

        var transaction = await _context.Transactions.FindAsync(transactionId);
        if (transaction == null)
        {
            _logger?.LogWarning("Transaction ID={Id} not found for voiding", transactionId);
            return false;
        }

        if (transaction.IsVoided)
        {
            _logger?.LogDebug("Transaction ID={Id} is already voided", transactionId);
            return false;
        }

        transaction.IsVoided = true;
        transaction.VoidedReason = reason;
        transaction.VoidedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger?.LogInformation(
            "Voided transaction ID={Id}, Type={Type}, Description={Description}, Reason={Reason}",
            transactionId,
            transaction.Type,
            transaction.Description,
            reason);

        return true;
    }

    /// <summary>
    /// Adds an attachment to a transaction.
    /// </summary>
    public async Task<TransactionAttachment> AddAttachmentAsync(int transactionId, TransactionAttachment attachment)
    {
        var transaction = await _context.Transactions.FindAsync(transactionId);
        if (transaction == null)
        {
            throw new InvalidOperationException($"Transaction with ID {transactionId} not found");
        }

        attachment.TransactionId = transactionId;
        attachment.CreatedUtc = DateTime.UtcNow;

        _context.TransactionAttachments.Add(attachment);
        await _context.SaveChangesAsync();

        _logger?.LogInformation("Added attachment to transaction ID={TransactionId}, File={FileName}",
            transactionId, attachment.FileName);

        return attachment;
    }

    /// <summary>
    /// Removes an attachment from a transaction.
    /// </summary>
    public async Task DeleteAttachmentAsync(int attachmentId)
    {
        var attachment = await _context.TransactionAttachments.FindAsync(attachmentId);
        if (attachment == null)
        {
            throw new InvalidOperationException($"Attachment with ID {attachmentId} not found");
        }

        _context.TransactionAttachments.Remove(attachment);
        await _context.SaveChangesAsync();

        _logger?.LogInformation("Deleted attachment ID={AttachmentId}, File={FileName}",
            attachmentId, attachment.FileName);
    }

    /// <summary>
    /// Gets financial summary for a date range.
    /// </summary>
    public async Task<(int TotalIncome, int TotalExpense, int NetBalance)> GetFinancialSummaryAsync(
        DateTime startDate,
        DateTime endDate,
        bool includeProjected = false)
    {
        var query = _context.Transactions
            .Where(t => t.TransactionDate >= startDate && t.TransactionDate <= endDate);

        if (!includeProjected)
        {
            query = query.Where(t => !t.IsProjected);
        }

        var totalIncome = await query.SumAsync(t => t.IncomeCents);
        var totalExpense = await query.SumAsync(t => t.ExpenseCents);
        var netBalance = totalIncome - totalExpense;

        _logger?.LogInformation(
            "Financial summary from {Start} to {End}: Income={Income}, Expense={Expense}, Net={Net}",
            startDate, endDate, totalIncome, totalExpense, netBalance);

        return (totalIncome, totalExpense, netBalance);
    }

    /// <summary>
    /// Gets transactions by type.
    /// </summary>
    public async Task<List<Transaction>> GetTransactionsByTypeAsync(TransactionType type, int? year = null)
    {
        var query = _context.Transactions
            .Include(t => t.Socio)
            .Include(t => t.Cliente)
            .Include(t => t.Evento)
            .Where(t => t.Type == type);

        if (year.HasValue)
        {
            var startDate = new DateTime(year.Value, 1, 1);
            var endDate = new DateTime(year.Value, 12, 31, 23, 59, 59);
            query = query.Where(t => t.TransactionDate >= startDate && t.TransactionDate <= endDate);
        }

        return await query
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedUtc)
            .ToListAsync();
    }

    /// <summary>
    /// Validates a transaction before saving.
    /// </summary>
    private void ValidateTransaction(Transaction transaction)
    {
        if (string.IsNullOrWhiteSpace(transaction.Description))
        {
            throw new ArgumentException("Transaction description is required");
        }

        if (transaction.IncomeCents < 0)
        {
            throw new ArgumentException("Income cannot be negative");
        }

        if (transaction.ExpenseCents < 0)
        {
            throw new ArgumentException("Expense cannot be negative");
        }

        if (transaction.IncomeCents > 0 && transaction.ExpenseCents > 0)
        {
            throw new ArgumentException("Transaction cannot have both income and expense - must be one or the other");
        }

        if (transaction.IncomeCents == 0 && transaction.ExpenseCents == 0)
        {
            throw new ArgumentException("Transaction must have either income or expense amount");
        }

        // Allow future dates but automatically mark as projected
        if (transaction.TransactionDate > DateTime.Today)
        {
            transaction.IsProjected = true;
            _logger?.LogDebug("Transaction date {Date} is in the future - marking as projected", transaction.TransactionDate);
        }
    }
}
