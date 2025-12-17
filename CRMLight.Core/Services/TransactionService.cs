using CRMLight.Core.Data;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

/// <summary>
/// Service for managing financial transactions.
/// This is the core service for recording all income and expenses in the system.
/// </summary>
public class TransactionService(AppDbContext context, ILogger<TransactionService>? logger = null)
{
    private readonly AppDbContext _context = context;
    private readonly ILogger<TransactionService>? _logger = logger;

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
                .ThenInclude(r => r!.Person)
            .Include(t => t.EventoLancamento)
                .ThenInclude(el => el!.Evento)
            .Include(t => t.EquipmentSale)
                .ThenInclude(es => es!.Item)
            .Include(t => t.EquipmentStockEntry)
                .ThenInclude(se => se!.Item)
            .Include(t => t.Evento)
            .Include(t => t.Person)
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
                .ThenInclude(r => r!.Person)
            .Include(t => t.EventoLancamento)
                .ThenInclude(el => el!.Evento)
            .Include(t => t.EquipmentSale)
                .ThenInclude(es => es!.Item)
            .Include(t => t.EquipmentStockEntry)
                .ThenInclude(se => se!.Item)
            .Include(t => t.Evento)
            .Include(t => t.Person)
            .Include(t => t.Attachments)
            .Where(t => t.TransactionDate >= startDate && t.TransactionDate <= endDate && !t.IsVoided)
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedUtc)
            .ThenBy(t => t.Type)
            .ToListAsync();
    }

    /// <summary>
    /// Gets the most recent transactions regardless of date, ordered by date descending.
    /// </summary>
    /// <param name="count">Number of transactions to retrieve.</param>
    public async Task<List<Transaction>> GetRecentTransactionsAsync(int count)
    {
        _logger?.LogDebug("Fetching {Count} most recent transactions", count);

        return await _context.Transactions
            .Include(t => t.Receipt)
                .ThenInclude(r => r!.Person)
            .Include(t => t.EventoLancamento)
                .ThenInclude(el => el!.Evento)
            .Include(t => t.EquipmentSale)
                .ThenInclude(es => es!.Item)
            .Include(t => t.EquipmentStockEntry)
                .ThenInclude(se => se!.Item)
            .Include(t => t.Evento)
            .Include(t => t.Person)
            .Include(t => t.Attachments)
            .Where(t => !t.IsVoided)
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.ID)
            .Take(count)
            .ToListAsync();
    }

    /// <summary>
    /// Gets the net balance (income - expense) of all non-voided transactions.
    /// </summary>
    public async Task<int> GetNetBalanceAsync()
    {
        return await _context.Transactions
            .Where(t => !t.IsVoided)
            .SumAsync(t => t.IncomeCents - t.ExpenseCents);
    }

    /// <summary>
    /// Gets a single transaction by ID with all related data.
    /// </summary>
    public async Task<Transaction?> GetTransactionByIdAsync(int id)
    {
        return await _context.Transactions
            .Include(t => t.Receipt)
                .ThenInclude(r => r!.Person)
            .Include(t => t.EventoLancamento)
                .ThenInclude(el => el!.Evento)
            .Include(t => t.EquipmentSale)
                .ThenInclude(es => es!.Item)
            .Include(t => t.EquipmentStockEntry)
                .ThenInclude(se => se!.Item)
            .Include(t => t.Evento)
            .Include(t => t.Person)
            .Include(t => t.Attachments)
            .FirstOrDefaultAsync(t => t.ID == id);
    }

    /// <summary>
    /// Gets all quota payment transactions for a person that do not have an associated receipt.
    /// These are transactions created when the user opted to skip receipt generation.
    /// </summary>
    /// <param name="personId">The person's ID</param>
    /// <returns>List of transactions without receipts</returns>
    public async Task<List<Transaction>> GetQuotaPaymentsWithoutReceiptAsync(int personId)
    {
        _logger?.LogDebug("Fetching quota payment transactions without receipts for person {PersonId}", personId);

        return await _context.Transactions
            .Include(t => t.Person)
            .Where(t => t.PersonId == personId
                     && t.Type == TransactionType.QuotaPayment
                     && t.ReceiptId == null
                     && !t.IsVoided)
            .OrderByDescending(t => t.TransactionDate)
            .ToListAsync();
    }

    /// <summary>
    /// Links an existing transaction to a receipt.
    /// Used when generating a receipt for a transaction that was created without one.
    /// </summary>
    /// <param name="transactionId">The transaction ID</param>
    /// <param name="receiptId">The receipt ID to link</param>
    public async Task LinkTransactionToReceiptAsync(int transactionId, int receiptId)
    {
        var transaction = await _context.Transactions.FindAsync(transactionId);
        if (transaction == null)
        {
            throw new ArgumentException($"Transaction {transactionId} not found");
        }

        transaction.ReceiptId = receiptId;
        transaction.ModifiedUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger?.LogInformation("Linked transaction {TransactionId} to receipt {ReceiptId}", transactionId, receiptId);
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

        var existing = await _context.Transactions.FindAsync(transaction.ID)
            ?? throw new InvalidOperationException($"Transaction with ID {transaction.ID} not found");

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
            .FirstOrDefaultAsync(t => t.ID == id)
            ?? throw new InvalidOperationException($"Transaction with ID {id} not found");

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
        if (transaction is null)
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
    public async Task<Attachment> AddAttachmentAsync(int transactionId, Attachment attachment)
    {
        _ = await _context.Transactions.FindAsync(transactionId)
            ?? throw new InvalidOperationException($"Transaction with ID {transactionId} not found");

        attachment.TransactionId = transactionId;
        attachment.Type = AttachmentType.TransactionDocument;
        attachment.CreatedUtc = DateTime.UtcNow;

        _context.Attachments.Add(attachment);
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
        var attachment = await _context.Attachments.FindAsync(attachmentId)
            ?? throw new InvalidOperationException($"Attachment with ID {attachmentId} not found");

        _context.Attachments.Remove(attachment);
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
            .Include(t => t.Person)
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

    // ============================================================================
    // MANUAL TRANSACTION HELPERS
    // ============================================================================

    /// <summary>
    /// Creates a manual transaction (initial balance, cash deposit/withdrawal, bank transfer, or correction).
    /// Requires explicit description and optional attachment for audit purposes.
    /// </summary>
    /// <param name="type">Type of manual transaction</param>
    /// <param name="transactionDate">Date of the transaction</param>
    /// <param name="description">Clear description of the transaction (required for audit)</param>
    /// <param name="amountCents">Amount in cents (positive for income, negative for expense)</param>
    /// <param name="paymentMethod">Payment method (e.g., "Cash", "Bank Transfer", "MBWay")</param>
    /// <param name="externalReference">External reference (e.g., bank transaction ID, deposit slip number)</param>
    /// <param name="notes">Additional notes explaining the transaction (recommended for corrections)</param>
    /// <param name="personId">Optional person ID if the transaction is related to a specific person</param>
    /// <returns>The created transaction</returns>
    /// <exception cref="ArgumentException">If the transaction type is not a manual type or required fields are missing</exception>
    public async Task<Transaction> CreateManualTransactionAsync(
        TransactionType type,
        DateTime transactionDate,
        string description,
        int amountCents,
        string? paymentMethod = null,
        string? externalReference = null,
        string? notes = null,
        int? personId = null)
    {
        // Validate that this is a manual transaction type
        if (type is not (TransactionType.InitialBalance or TransactionType.CashDeposit or
                        TransactionType.CashWithdrawal or TransactionType.BankTransfer or
                        TransactionType.Correction))
        {
            throw new ArgumentException($"Transaction type {type} is not a manual transaction type", nameof(type));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Description is required for manual transactions", nameof(description));
        }

        if (amountCents == 0)
        {
            throw new ArgumentException("Amount cannot be zero", nameof(amountCents));
        }

        // Corrections should have a note explaining why
        if (type == TransactionType.Correction && string.IsNullOrWhiteSpace(notes))
        {
            _logger?.LogWarning("Creating correction transaction without notes - this should have an explanation");
        }

        var transaction = new Transaction
        {
            Type = type,
            TransactionDate = transactionDate,
            Description = description,
            IncomeCents = amountCents > 0 ? amountCents : 0,
            ExpenseCents = amountCents < 0 ? Math.Abs(amountCents) : 0,
            PaymentMethod = paymentMethod,
            ExternalReference = externalReference,
            Notes = notes,
            PersonId = personId,
            IsProjected = false, // Manual transactions are always confirmed
            CreatedUtc = DateTime.UtcNow
        };

        return await CreateTransactionAsync(transaction);
    }

    /// <summary>
    /// Creates a quota payment transaction without a receipt.
    /// Use this when the user opts to skip receipt generation but the payment still needs to be recorded.
    /// </summary>
    /// <param name="personId">The ID of the person making the payment</param>
    /// <param name="amountCents">Payment amount in cents</param>
    /// <param name="description">Payment description (e.g., "Quota Semestral 2025")</param>
    /// <param name="transactionDate">Date of the transaction</param>
    /// <param name="skipReceiptNote">Note indicating receipt was skipped (for audit trail)</param>
    /// <returns>The created transaction</returns>
    public async Task<Transaction> CreateQuotaPaymentWithoutReceiptAsync(
        int personId,
        int amountCents,
        string description,
        DateTime transactionDate,
        string? skipReceiptNote = null)
    {
        var transaction = new Transaction
        {
            TransactionDate = transactionDate,
            Type = TransactionType.QuotaPayment,
            Description = description,
            IncomeCents = amountCents,
            ExpenseCents = 0,
            ReceiptId = null,
            PersonId = personId,
            PaymentMethod = null,
            ExternalReference = null,
            Notes = skipReceiptNote,
            IsProjected = false,
            CreatedUtc = DateTime.UtcNow,
            ModifiedUtc = DateTime.UtcNow
        };

        var created = await CreateTransactionAsync(transaction);
        _logger?.LogInformation("Created quota payment transaction {TransactionId} for person {PersonId} (no receipt)", created.ID, personId);
        return created;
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