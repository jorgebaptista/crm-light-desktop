using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests for the complete manual transaction workflow including attachments.
/// </summary>
public class ManualTransactionIntegrationTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly TransactionService _transactionService;
    private readonly string _testAttachmentsDir;

    public ManualTransactionIntegrationTests()
    {
        (_context, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        _transactionService = new TransactionService(_context);

        // Create temporary test directory for attachments
        _testAttachmentsDir = Path.Combine(Path.GetTempPath(), $"test_attachments_{Guid.NewGuid()}");
        Directory.CreateDirectory(_testAttachmentsDir);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();

        // Cleanup test directory
        if (Directory.Exists(_testAttachmentsDir))
        {
            Directory.Delete(_testAttachmentsDir, true);
        }
    }

    #region Complete Workflow Tests

    [Fact]
    public async Task CompleteWorkflow_CreateInitialBalance_Success()
    {
        // Arrange
        var type = TransactionType.InitialBalance;
        var date = new DateTime(2025, 1, 1);
        var description = "Opening balance for 2025";
        var amountCents = 250000;
        var paymentMethod = "Cash";
        var externalRef = "2024-FINAL";
        var notes = "Migrated from old system";

        // Act - Create transaction
        var transaction = await _transactionService.CreateManualTransactionAsync(
            type: type,
            transactionDate: date,
            description: description,
            amountCents: amountCents,
            paymentMethod: paymentMethod,
            externalReference: externalRef,
            notes: notes
        );

        // Assert - Verify transaction created
        Assert.NotNull(transaction);
        Assert.True(transaction.ID > 0);

        // Assert - Verify saved to database
        var saved = await _context.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.ID == transaction.ID);

        Assert.NotNull(saved);
        Assert.Equal(type, saved.Type);
        Assert.Equal(date, saved.TransactionDate);
        Assert.Equal(description, saved.Description);
        Assert.Equal(amountCents, saved.IncomeCents);
        Assert.Equal(0, saved.ExpenseCents);
        Assert.Equal(paymentMethod, saved.PaymentMethod);
        Assert.Equal(externalRef, saved.ExternalReference);
        Assert.Equal(notes, saved.Notes);
        Assert.False(saved.IsVoided);
        Assert.False(saved.IsProjected);
        Assert.NotEqual(default, saved.CreatedUtc);
    }

    [Fact]
    public async Task CompleteWorkflow_WithAttachment_SavesCorrectly()
    {
        // Arrange
        var transaction = await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.BankTransfer,
            transactionDate: DateTime.Today,
            description: "Transfer with proof",
            amountCents: 50000
        );

        // Create a test file
        var testFileName = "proof_of_payment.pdf";
        var testFilePath = Path.Combine(_testAttachmentsDir, testFileName);
        var testContent = new byte[] { 0x25, 0x50, 0x44, 0x46 }; // PDF header
        await File.WriteAllBytesAsync(testFilePath, testContent);

        // Act - Add attachment
        var attachment = new CRMLight.Core.Models.Attachment
        {
            TransactionId = transaction.ID,
            Type = AttachmentType.TransactionDocument,
            FileName = testFileName,
            FilePath = testFilePath,
            FileSizeBytes = testContent.Length,
            ContentType = "application/pdf",
            CreatedUtc = DateTime.UtcNow
        };

        var savedAttachment = await _transactionService.AddAttachmentAsync(transaction.ID, attachment);

        // Assert
        Assert.NotNull(savedAttachment);
        Assert.True(savedAttachment.ID > 0);
        Assert.Equal(transaction.ID, savedAttachment.TransactionId);
        Assert.Equal(testFileName, savedAttachment.FileName);
        Assert.Equal(testFilePath, savedAttachment.FilePath);
        Assert.Equal(testContent.Length, savedAttachment.FileSizeBytes);

        // Verify attachment is linked to transaction
        var transactionWithAttachments = await _context.Transactions
            .Include(t => t.Attachments)
            .FirstAsync(t => t.ID == transaction.ID);

        Assert.Single(transactionWithAttachments.Attachments);
        Assert.Equal(testFileName, transactionWithAttachments.Attachments.First().FileName);
    }

    [Fact]
    public async Task CompleteWorkflow_MultipleAttachments_AllSaved()
    {
        // Arrange
        var transaction = await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.Correction,
            transactionDate: DateTime.Today,
            description: "Correction with multiple proofs",
            amountCents: 1250,
            notes: "Balance adjustment"
        );

        // Act - Add multiple attachments
        var attachments = new List<CRMLight.Core.Models.Attachment>();
        for (int i = 1; i <= 3; i++)
        {
            var fileName = $"document_{i}.pdf";
            var filePath = Path.Combine(_testAttachmentsDir, fileName);
            await File.WriteAllTextAsync(filePath, $"Document {i} content");

            var attachment = new CRMLight.Core.Models.Attachment
            {
                TransactionId = transaction.ID,
                Type = AttachmentType.TransactionDocument,
                FileName = fileName,
                FilePath = filePath,
                FileSizeBytes = new FileInfo(filePath).Length,
                ContentType = "application/pdf",
                CreatedUtc = DateTime.UtcNow
            };

            attachments.Add(await _transactionService.AddAttachmentAsync(transaction.ID, attachment));
        }

        // Assert
        Assert.Equal(3, attachments.Count);
        Assert.All(attachments, a => Assert.True(a.ID > 0));

        var transactionWithAttachments = await _context.Transactions
            .Include(t => t.Attachments)
            .FirstAsync(t => t.ID == transaction.ID);

        Assert.Equal(3, transactionWithAttachments.Attachments.Count);
    }

    #endregion Complete Workflow Tests

    #region Year-End Scenario Tests

    [Fact]
    public async Task YearEndScenario_InitialBalanceAndTransactions_CorrectTotals()
    {
        // Arrange - Simulate year-end scenario
        var year = 2025;

        // Opening balance
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: new DateTime(year, 1, 1),
            description: "Opening balance 2025",
            amountCents: 500000 // �5,000
        );

        // Monthly income
        for (int month = 1; month <= 12; month++)
        {
            await _transactionService.CreateManualTransactionAsync(
                type: TransactionType.CashDeposit,
                transactionDate: new DateTime(year, month, 15),
                description: $"Monthly income {month}",
                amountCents: 10000 // �100/month
            );
        }

        // Quarterly expenses
        for (int quarter = 1; quarter <= 4; quarter++)
        {
            await _transactionService.CreateManualTransactionAsync(
                type: TransactionType.CashWithdrawal,
                transactionDate: new DateTime(year, quarter * 3, 1),
                description: $"Q{quarter} expenses",
                amountCents: -25000 // -�250/quarter
            );
        }

        // Act - Get all transactions for the year
        var transactions = await _transactionService.GetTransactionsForYearAsync(year);

        // Assert
        var totalIncome = transactions
            .Where(t => !t.IsVoided)
            .Sum(t => t.IncomeCents);

        var totalExpense = transactions
            .Where(t => !t.IsVoided)
            .Sum(t => t.ExpenseCents);

        // Opening: �5,000 + (12 � �100) = �6,200
        Assert.Equal(620000, totalIncome);

        // Expenses: 4 � �250 = �1,000
        Assert.Equal(100000, totalExpense);

        // Net: �6,200 - �1,000 = �5,200
        var netBalance = totalIncome - totalExpense;
        Assert.Equal(520000, netBalance);
    }

    #endregion Year-End Scenario Tests

    #region Migration Scenario Tests

    [Fact]
    public async Task MigrationScenario_ImportHistoricalData_Success()
    {
        // Arrange - Simulate importing historical data from another system
        var historicalTransactions = new[]
        {
            (Date: new DateTime(2024, 1, 1), Desc: "2024 Opening", Amount: 300000),
            (Date: new DateTime(2024, 6, 15), Desc: "Mid-year donation", Amount: 50000),
            (Date: new DateTime(2024, 12, 31), Desc: "Year-end expenses", Amount: -25000)
        };

        // Act - Import each transaction
        var imported = new List<Transaction>();
        foreach (var (Date, Desc, Amount) in historicalTransactions)
        {
            var transaction = await _transactionService.CreateManualTransactionAsync(
                type: Amount > 0 ? TransactionType.CashDeposit : TransactionType.CashWithdrawal,
                transactionDate: Date,
                description: Desc,
                amountCents: Amount,
                notes: "Imported from legacy system"
            );
            imported.Add(transaction);
        }

        // Assert - All imported successfully
        Assert.Equal(3, imported.Count);
        Assert.All(imported, t => Assert.NotNull(t.Notes));
        Assert.All(imported, t => Assert.Contains("Imported from legacy system", t.Notes));

        // Verify final balance
        var totalIncome = imported.Sum(t => t.IncomeCents);
        var totalExpense = imported.Sum(t => t.ExpenseCents);
        var netBalance = totalIncome - totalExpense;

        // �3,000 + �500 - �250 = �3,250
        Assert.Equal(325000, netBalance);
    }

    #endregion Migration Scenario Tests

    #region Correction Workflow Tests

    [Fact]
    public async Task CorrectionWorkflow_FixDuplicateEntry_BalancesCorrected()
    {
        // Arrange - Create a duplicate that needs correction
        var duplicateAmount = 10000;

        var transaction1 = await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: DateTime.Today,
            description: "Duplicate entry",
            amountCents: duplicateAmount
        );

        // User realizes this was a duplicate and creates correction
        // Act - Create negative correction to cancel out
        var correction = await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.Correction,
            transactionDate: DateTime.Today,
            description: "Correction for duplicate",
            amountCents: -duplicateAmount,
            notes: $"Reversing duplicate transaction ID {transaction1.ID}"
        );

        // Assert
        var allTransactions = await _context.Transactions.ToListAsync();
        var totalNet = allTransactions.Sum(t => t.NetAmountCents);

        Assert.Equal(0, totalNet); // Should balance out
        Assert.Contains($"Reversing duplicate transaction ID {transaction1.ID}", correction.Notes);
    }

    #endregion Correction Workflow Tests

    #region Attachment Deletion Tests

    [Fact]
    public async Task DeleteAttachment_RemovesFromDatabase()
    {
        // Arrange
        var transaction = await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.BankTransfer,
            transactionDate: DateTime.Today,
            description: "Transfer with attachment",
            amountCents: 10000
        );

        var testFile = Path.Combine(_testAttachmentsDir, "test.pdf");
        await File.WriteAllTextAsync(testFile, "Test content");

        var attachment = new CRMLight.Core.Models.Attachment
        {
            TransactionId = transaction.ID,
            Type = AttachmentType.TransactionDocument,
            FileName = "test.pdf",
            FilePath = testFile,
            FileSizeBytes = new FileInfo(testFile).Length,
            ContentType = "application/pdf",
            CreatedUtc = DateTime.UtcNow
        };

        var savedAttachment = await _transactionService.AddAttachmentAsync(transaction.ID, attachment);

        // Act
        await _transactionService.DeleteAttachmentAsync(savedAttachment.ID);

        // Assert
        var deletedAttachment = await _context.Attachments.FindAsync(savedAttachment.ID);
        Assert.Null(deletedAttachment);

        // Transaction should still exist
        var transactionStillExists = await _context.Transactions.FindAsync(transaction.ID);
        Assert.NotNull(transactionStillExists);
    }

    #endregion Attachment Deletion Tests

    #region Voiding Tests

    [Fact]
    public async Task VoidManualTransaction_MarksAsVoided()
    {
        // Arrange
        var transaction = await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: DateTime.Today,
            description: "Transaction to void",
            amountCents: 5000
        );

        // Act
        var reason = "Entered in error";
        var voided = await _transactionService.VoidTransactionAsync(transaction.ID, reason);

        // Assert
        Assert.True(voided);

        var voidedTransaction = await _context.Transactions.FindAsync(transaction.ID);
        Assert.NotNull(voidedTransaction);
        Assert.True(voidedTransaction.IsVoided);
        Assert.Equal(reason, voidedTransaction.VoidedReason);
        Assert.NotNull(voidedTransaction.VoidedAt);
    }

    #endregion Voiding Tests

    #region Data Integrity Tests

    [Fact]
    public async Task TransactionDeletion_CascadesAttachments()
    {
        // Arrange
        var transaction = await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.BankTransfer,
            transactionDate: DateTime.Today,
            description: "Transaction with attachments",
            amountCents: 10000
        );

        // Add attachment
        var testFile = Path.Combine(_testAttachmentsDir, "test.pdf");
        await File.WriteAllTextAsync(testFile, "Test");

        var attachment = new CRMLight.Core.Models.Attachment
        {
            TransactionId = transaction.ID,
            Type = AttachmentType.TransactionDocument,
            FileName = "test.pdf",
            FilePath = testFile,
            FileSizeBytes = new FileInfo(testFile).Length,
            ContentType = "application/pdf",
            CreatedUtc = DateTime.UtcNow
        };

        await _transactionService.AddAttachmentAsync(transaction.ID, attachment);

        // Act - Delete transaction
        await _transactionService.DeleteTransactionAsync(transaction.ID);

        // Assert - Transaction and attachments should be gone
        var deletedTransaction = await _context.Transactions.FindAsync(transaction.ID);
        Assert.Null(deletedTransaction);

        var orphanedAttachments = await _context.Attachments
            .Where(a => a.TransactionId == transaction.ID)
            .ToListAsync();
        Assert.Empty(orphanedAttachments);
    }

    #endregion Data Integrity Tests
}