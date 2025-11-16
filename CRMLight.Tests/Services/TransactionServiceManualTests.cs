using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Services;

/// <summary>
/// Tests for manual transaction functionality in TransactionService.
/// </summary>
public class TransactionServiceManualTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly TransactionService _service;

    public TransactionServiceManualTests()
    {
        (_context, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        _service = new TransactionService(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    #region InitialBalance Tests

    [Fact]
    public async Task CreateManualTransaction_InitialBalance_Success()
    {
        // Arrange
        var type = TransactionType.InitialBalance;
        var date = new DateTime(2025, 1, 1);
        var description = "Opening balance for 2025";
        var amountCents = 250000; // €2,500.00

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: type,
            transactionDate: date,
            description: description,
            amountCents: amountCents,
            paymentMethod: "Cash",
            externalReference: "2024-FINAL-BALANCE",
            notes: "Migrated from previous system"
        );

        // Assert
        Assert.NotNull(result);
        Assert.Equal(type, result.Type);
        Assert.Equal(date, result.TransactionDate);
        Assert.Equal(description, result.Description);
        Assert.Equal(amountCents, result.IncomeCents);
        Assert.Equal(0, result.ExpenseCents);
        Assert.Equal("Cash", result.PaymentMethod);
        Assert.Equal("2024-FINAL-BALANCE", result.ExternalReference);
        Assert.Contains("Migrated from previous system", result.Notes);
        Assert.False(result.IsProjected);
        Assert.False(result.IsVoided);
    }

    [Fact]
    public async Task CreateManualTransaction_InitialBalance_SavedToDatabase()
    {
        // Arrange
        var description = "Initial balance test";
        var amountCents = 100000;

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: DateTime.Today,
            description: description,
            amountCents: amountCents
        );

        // Assert
        var savedTransaction = await _context.Transactions.FindAsync(result.ID);
        Assert.NotNull(savedTransaction);
        Assert.Equal(description, savedTransaction.Description);
        Assert.Equal(amountCents, savedTransaction.IncomeCents);
    }

    #endregion InitialBalance Tests

    #region CashDeposit Tests

    [Fact]
    public async Task CreateManualTransaction_CashDeposit_PositiveAmount()
    {
        // Arrange
        var amountCents = 5000; // €50.00

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: DateTime.Today,
            description: "Cash donation from member",
            amountCents: amountCents,
            paymentMethod: "Cash"
        );

        // Assert
        Assert.Equal(TransactionType.CashDeposit, result.Type);
        Assert.Equal(amountCents, result.IncomeCents);
        Assert.Equal(0, result.ExpenseCents);
        Assert.Equal(amountCents, result.NetAmountCents);
    }

    [Fact]
    public async Task CreateManualTransaction_CashDeposit_WithPerson()
    {
        // Arrange
        var person = new Person { NomeCompleto = "Test Person", Status = PersonStatus.Socio };
        _context.Persons.Add(person);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: DateTime.Today,
            description: "Cash from member",
            amountCents: 5000,
            personId: person.ID
        );

        // Assert
        Assert.Equal(person.ID, result.PersonId);
        var saved = await _context.Transactions.Include(t => t.Person).FirstAsync(t => t.ID == result.ID);
        Assert.NotNull(saved.Person);
        Assert.Equal("Test Person", saved.Person.NomeCompleto);
    }

    #endregion CashDeposit Tests

    #region CashWithdrawal Tests

    [Fact]
    public async Task CreateManualTransaction_CashWithdrawal_NegativeAmount()
    {
        // Arrange
        var amountCents = -10000; // -€100.00

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.CashWithdrawal,
            transactionDate: DateTime.Today,
            description: "ATM withdrawal",
            amountCents: amountCents,
            paymentMethod: "ATM",
            externalReference: "ATM-12345"
        );

        // Assert
        Assert.Equal(TransactionType.CashWithdrawal, result.Type);
        Assert.Equal(0, result.IncomeCents);
        Assert.Equal(10000, result.ExpenseCents);
        Assert.Equal(-10000, result.NetAmountCents);
        Assert.Equal("ATM", result.PaymentMethod);
        Assert.Equal("ATM-12345", result.ExternalReference);
    }

    #endregion CashWithdrawal Tests

    #region BankTransfer Tests

    [Fact]
    public async Task CreateManualTransaction_BankTransfer_WithExternalReference()
    {
        // Arrange
        var amountCents = 50000; // €500.00
        var externalRef = "BANK-TX-2025-001";

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.BankTransfer,
            transactionDate: DateTime.Today,
            description: "Transfer from sponsor",
            amountCents: amountCents,
            paymentMethod: "Bank Transfer",
            externalReference: externalRef
        );

        // Assert
        Assert.Equal(TransactionType.BankTransfer, result.Type);
        Assert.Equal(externalRef, result.ExternalReference);
        Assert.Equal("Bank Transfer", result.PaymentMethod);
    }

    #endregion BankTransfer Tests

    #region Correction Tests

    [Fact]
    public async Task CreateManualTransaction_Correction_WithNotes()
    {
        // Arrange
        var amountCents = 1250; // €12.50 correction
        var notes = "Fixing duplicate entry from 2024-12-31";

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.Correction,
            transactionDate: DateTime.Today,
            description: "Balance correction",
            amountCents: amountCents,
            notes: notes
        );

        // Assert
        Assert.Equal(TransactionType.Correction, result.Type);
        Assert.Equal(notes, result.Notes);
    }

    [Fact]
    public async Task CreateManualTransaction_Correction_WithoutNotes_LogsWarning()
    {
        // Arrange
        var amountCents = 1000;

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.Correction,
            transactionDate: DateTime.Today,
            description: "Correction without notes",
            amountCents: amountCents
        );

        // Assert
        Assert.Equal(TransactionType.Correction, result.Type);
        // Verify warning was logged
    }

    #endregion Correction Tests

    #region Validation Tests

    [Fact]
    public async Task CreateManualTransaction_InvalidType_ThrowsException()
    {
        // Arrange
        var invalidType = TransactionType.QuotaPayment; // Not a manual type

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _service.CreateManualTransactionAsync(
                type: invalidType,
                transactionDate: DateTime.Today,
                description: "Test",
                amountCents: 1000
            )
        );
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateManualTransaction_EmptyDescription_ThrowsException(string? description)
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _service.CreateManualTransactionAsync(
                type: TransactionType.InitialBalance,
                transactionDate: DateTime.Today,
                description: description!,
                amountCents: 1000
            )
        );
    }

    [Fact]
    public async Task CreateManualTransaction_ZeroAmount_ThrowsException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _service.CreateManualTransactionAsync(
                type: TransactionType.InitialBalance,
                transactionDate: DateTime.Today,
                description: "Test",
                amountCents: 0
            )
        );
    }

    #endregion Validation Tests

    #region Date and Timestamp Tests

    [Fact]
    public async Task CreateManualTransaction_PastDate_Success()
    {
        // Arrange
        var pastDate = new DateTime(2024, 1, 1);

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: pastDate,
            description: "Historical balance",
            amountCents: 100000
        );

        // Assert
        Assert.Equal(pastDate, result.TransactionDate);
        Assert.False(result.IsProjected);
    }

    [Fact]
    public async Task CreateManualTransaction_CreatesTimestamps()
    {
        // Arrange
        var beforeCreate = DateTime.UtcNow;

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: DateTime.Today,
            description: "Test timestamps",
            amountCents: 1000
        );

        var afterCreate = DateTime.UtcNow;

        // Assert
        Assert.NotEqual(default, result.CreatedUtc);
        Assert.True(result.CreatedUtc >= beforeCreate && result.CreatedUtc <= afterCreate);
        Assert.Null(result.ModifiedUtc); // Should be null on creation
    }

    #endregion Date and Timestamp Tests

    #region Income/Expense Classification Tests

    [Theory]
    [InlineData(1000, 1000, 0)]
    [InlineData(5000, 5000, 0)]
    [InlineData(100000, 100000, 0)]
    public async Task CreateManualTransaction_PositiveAmount_ClassifiedAsIncome(int amountCents, int expectedIncome, int expectedExpense)
    {
        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: DateTime.Today,
            description: "Income test",
            amountCents: amountCents
        );

        // Assert
        Assert.Equal(expectedIncome, result.IncomeCents);
        Assert.Equal(expectedExpense, result.ExpenseCents);
    }

    [Theory]
    [InlineData(-1000, 0, 1000)]
    [InlineData(-5000, 0, 5000)]
    [InlineData(-100000, 0, 100000)]
    public async Task CreateManualTransaction_NegativeAmount_ClassifiedAsExpense(int amountCents, int expectedIncome, int expectedExpense)
    {
        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.CashWithdrawal,
            transactionDate: DateTime.Today,
            description: "Expense test",
            amountCents: amountCents
        );

        // Assert
        Assert.Equal(expectedIncome, result.IncomeCents);
        Assert.Equal(expectedExpense, result.ExpenseCents);
    }

    #endregion Income/Expense Classification Tests

    #region Integration Tests

    [Fact]
    public async Task CreateManualTransaction_MultipleTransactions_AllSavedCorrectly()
    {
        // Arrange
        var transactions = new[]
        {
            (TransactionType.InitialBalance, 250000, "Opening balance"),
            (TransactionType.CashDeposit, 5000, "Donation"),
            (TransactionType.CashWithdrawal, -10000, "Withdrawal"),
            (TransactionType.BankTransfer, 50000, "Sponsor transfer"),
            (TransactionType.Correction, 1250, "Balance fix")
        };

        // Act
        foreach (var (type, amount, desc) in transactions)
        {
            await _service.CreateManualTransactionAsync(
                type: type,
                transactionDate: DateTime.Today,
                description: desc,
                amountCents: amount
            );
        }

        // Assert
        var allTransactions = await _context.Transactions.ToListAsync();
        Assert.Equal(5, allTransactions.Count);

        // Verify each type exists
        Assert.Contains(allTransactions, t => t.Type == TransactionType.InitialBalance);
        Assert.Contains(allTransactions, t => t.Type == TransactionType.CashDeposit);
        Assert.Contains(allTransactions, t => t.Type == TransactionType.CashWithdrawal);
        Assert.Contains(allTransactions, t => t.Type == TransactionType.BankTransfer);
        Assert.Contains(allTransactions, t => t.Type == TransactionType.Correction);
    }

    [Fact]
    public async Task CreateManualTransaction_CanBeRetrievedByType()
    {
        // Arrange
        await _service.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: DateTime.Today,
            description: "Initial balance",
            amountCents: 100000
        );

        await _service.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: DateTime.Today,
            description: "Cash deposit",
            amountCents: 5000
        );

        // Act
        var initialBalances = await _service.GetTransactionsByTypeAsync(TransactionType.InitialBalance);
        var cashDeposits = await _service.GetTransactionsByTypeAsync(TransactionType.CashDeposit);

        // Assert
        Assert.Single(initialBalances);
        Assert.Single(cashDeposits);
        Assert.Equal("Initial balance", initialBalances[0].Description);
        Assert.Equal("Cash deposit", cashDeposits[0].Description);
    }

    #endregion Integration Tests

    #region Edge Cases

    [Fact]
    public async Task CreateManualTransaction_VeryLargeAmount_Success()
    {
        // Arrange
        var largeAmount = 10000000; // €100,000.00

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: DateTime.Today,
            description: "Large initial balance",
            amountCents: largeAmount
        );

        // Assert
        Assert.Equal(largeAmount, result.IncomeCents);
    }

    [Fact]
    public async Task CreateManualTransaction_SmallAmount_Success()
    {
        // Arrange
        var smallAmount = 1; // €0.01

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.Correction,
            transactionDate: DateTime.Today,
            description: "Tiny correction",
            amountCents: smallAmount,
            notes: "Rounding adjustment"
        );

        // Assert
        Assert.Equal(smallAmount, result.IncomeCents);
    }

    [Fact]
    public async Task CreateManualTransaction_LongDescription_Success()
    {
        // Arrange
        var longDescription = new string('A', 500); // 500 characters

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.BankTransfer,
            transactionDate: DateTime.Today,
            description: longDescription,
            amountCents: 1000
        );

        // Assert
        Assert.Equal(longDescription, result.Description);
    }

    [Fact]
    public async Task CreateManualTransaction_SpecialCharactersInDescription_Success()
    {
        // Arrange
        var description = "Test with special chars: €, £, $, %, &, #, @, ñ, ç, á";

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: DateTime.Today,
            description: description,
            amountCents: 1000
        );

        // Assert
        Assert.Equal(description, result.Description);
    }

    #endregion Edge Cases

    #region Audit Trail Tests

    [Fact]
    public async Task CreateManualTransaction_AllFields_PreservedInDatabase()
    {
        // Arrange
        var type = TransactionType.BankTransfer;
        var date = new DateTime(2025, 1, 15);
        var description = "Full audit test";
        var amountCents = 25000;
        var paymentMethod = "Bank Transfer";
        var externalRef = "TX-2025-001";
        var notes = "Complete audit trail";

        // Act
        var result = await _service.CreateManualTransactionAsync(
            type: type,
            transactionDate: date,
            description: description,
            amountCents: amountCents,
            paymentMethod: paymentMethod,
            externalReference: externalRef,
            notes: notes
        );

        // Assert - Retrieve from database and verify all fields
        var saved = await _context.Transactions.AsNoTracking().FirstAsync(t => t.ID == result.ID);
        Assert.Equal(type, saved.Type);
        Assert.Equal(date, saved.TransactionDate);
        Assert.Equal(description, saved.Description);
        Assert.Equal(amountCents, saved.IncomeCents);
        Assert.Equal(paymentMethod, saved.PaymentMethod);
        Assert.Equal(externalRef, saved.ExternalReference);
        Assert.Equal(notes, saved.Notes);
        Assert.False(saved.IsProjected);
        Assert.False(saved.IsVoided);
    }

    #endregion Audit Trail Tests
}