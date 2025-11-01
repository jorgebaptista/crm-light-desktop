using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CRMLight.Tests.ViewModels;

/// <summary>
/// Tests for manual transactions appearing correctly in BalancoViewModel.
/// </summary>
public class BalancoViewModelManualTransactionTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly BalancoService _balancoService;
    private readonly TransactionService _transactionService;
    private readonly BalancoViewModel _viewModel;

    public BalancoViewModelManualTransactionTests()
    {
        (_context, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        
        _transactionService = new TransactionService(_context);
        _balancoService = new BalancoService(_transactionService, _context);
        _viewModel = new BalancoViewModel(_balancoService);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task LoadBalanco_WithInitialBalance_AppearsInBalanceSheet()
    {
        // Arrange
        var year = 2025;
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: new DateTime(year, 1, 1),
            description: "Opening balance 2025",
            amountCents: 250000
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        Assert.Single(_viewModel.BalancoItems);
        var item = _viewModel.BalancoItems.First();
        Assert.Equal("Opening balance 2025", item.TipoEvento);
        Assert.Equal(250000, item.Receitas);
        Assert.Equal(0, item.Despesas);
        Assert.Equal(250000, item.RunningBalanceCents);
    }

    [Fact]
    public async Task LoadBalanco_WithMultipleManualTransactions_CalculatesRunningBalanceCorrectly()
    {
        // Arrange
        var year = 2025;
        var date = new DateTime(year, 1, 1);

        // Create sequence of transactions
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: date,
            description: "Opening",
            amountCents: 100000 // €1,000
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: date.AddDays(1),
            description: "Deposit",
            amountCents: 50000 // +€500
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashWithdrawal,
            transactionDate: date.AddDays(2),
            description: "Withdrawal",
            amountCents: -30000 // -€300
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        Assert.Equal(3, _viewModel.BalancoItems.Count);
        
        // Check running balance progression (newest first in default view)
        var items = _viewModel.BalancoItems.OrderBy(i => i.DataEvento).ToList();
        Assert.Equal(100000, items[0].RunningBalanceCents); // €1,000
        Assert.Equal(150000, items[1].RunningBalanceCents); // €1,500
        Assert.Equal(120000, items[2].RunningBalanceCents); // €1,200
    }

    [Fact]
    public async Task LoadBalanco_CashDeposit_AppearsAsIncome()
    {
        // Arrange
        var year = 2025;
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(year, 6, 15),
            description: "Cash donation",
            amountCents: 5000,
            paymentMethod: "Cash"
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        var item = _viewModel.BalancoItems.First();
        Assert.Equal(5000, item.Receitas);
        Assert.Equal(0, item.Despesas);
        Assert.Equal(5000, item.Saldo);
        Assert.Equal("Cash", item.PaymentMethod);
    }

    [Fact]
    public async Task LoadBalanco_CashWithdrawal_AppearsAsExpense()
    {
        // Arrange
        var year = 2025;
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashWithdrawal,
            transactionDate: new DateTime(year, 6, 15),
            description: "ATM withdrawal",
            amountCents: -10000,
            paymentMethod: "ATM"
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        var item = _viewModel.BalancoItems.First();
        Assert.Equal(0, item.Receitas);
        Assert.Equal(10000, item.Despesas);
        Assert.Equal(-10000, item.Saldo);
        Assert.Equal("ATM", item.PaymentMethod);
    }

    [Fact]
    public async Task LoadBalanco_BankTransfer_ShowsExternalReference()
    {
        // Arrange
        var year = 2025;
        var externalRef = "BANK-TX-001";
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.BankTransfer,
            transactionDate: new DateTime(year, 3, 10),
            description: "Transfer from sponsor",
            amountCents: 50000,
            paymentMethod: "Bank Transfer",
            externalReference: externalRef
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        var item = _viewModel.BalancoItems.First();
        Assert.Equal("Transfer from sponsor", item.TipoEvento);
        // ExternalReference would be available in transaction details
        var transaction = await _transactionService.GetTransactionByIdAsync(item.TransactionId!.Value);
        Assert.Equal(externalRef, transaction!.ExternalReference);
    }

    [Fact]
    public async Task LoadBalanco_Correction_ShowsNotes()
    {
        // Arrange
        var year = 2025;
        var notes = "Fixed duplicate entry error";
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.Correction,
            transactionDate: new DateTime(year, 12, 31),
            description: "Balance correction",
            amountCents: 1250,
            notes: notes
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        var item = _viewModel.BalancoItems.First();
        Assert.Equal("Balance correction", item.TipoEvento);
        Assert.Contains(notes, item.Detalhes);
    }

    [Fact]
    public async Task LoadBalanco_MixedTransactionTypes_AllAppearCorrectly()
    {
        // Arrange
        var year = 2025;

        // Manual transactions
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: new DateTime(year, 1, 1),
            description: "Opening balance",
            amountCents: 100000
        );

        // Regular quota payment (simulated - would normally come from receipt)
        var person = new Person { NomeCompleto = "Test Person", Status = PersonStatus.Socio };
        _context.Persons.Add(person);
        await _context.SaveChangesAsync();

        var quotaTransaction = new Transaction
        {
            Type = TransactionType.QuotaPayment,
            TransactionDate = new DateTime(year, 2, 1),
            Description = "Quota payment",
            IncomeCents = 2500,
            ExpenseCents = 0,
            PersonId = person.ID,
            CreatedUtc = DateTime.UtcNow
        };
        await _transactionService.CreateTransactionAsync(quotaTransaction);

        // Another manual transaction
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(year, 3, 1),
            description: "Cash donation",
            amountCents: 5000
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        Assert.Equal(3, _viewModel.BalancoItems.Count);
        
        var initialBalance = _viewModel.BalancoItems.First(i => i.TipoEvento == "Opening balance");
        var quotaPayment = _viewModel.BalancoItems.First(i => i.TipoEvento == "Quota payment");
        var cashDonation = _viewModel.BalancoItems.First(i => i.TipoEvento == "Cash donation");

        Assert.Equal(100000, initialBalance.Receitas);
        Assert.Equal(2500, quotaPayment.Receitas);
        Assert.Equal(5000, cashDonation.Receitas);
    }

    [Fact]
    public async Task LoadBalanco_TotalIncome_IncludesManualTransactions()
    {
        // Arrange
        var year = 2025;
        
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: new DateTime(year, 1, 1),
            description: "Opening",
            amountCents: 100000
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(year, 2, 1),
            description: "Deposit",
            amountCents: 50000
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        Assert.Equal(150000, _viewModel.TotalReceitas);
    }

    [Fact]
    public async Task LoadBalanco_TotalExpenses_IncludesManualTransactions()
    {
        // Arrange
        var year = 2025;
        
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashWithdrawal,
            transactionDate: new DateTime(year, 1, 1),
            description: "Withdrawal 1",
            amountCents: -10000
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashWithdrawal,
            transactionDate: new DateTime(year, 2, 1),
            description: "Withdrawal 2",
            amountCents: -5000
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        Assert.Equal(15000, _viewModel.TotalDespesas);
    }

    [Fact]
    public async Task LoadBalanco_NetBalance_CalculatesCorrectlyWithManualTransactions()
    {
        // Arrange
        var year = 2025;
        
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: new DateTime(year, 1, 1),
            description: "Opening",
            amountCents: 100000 // +€1,000
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(year, 2, 1),
            description: "Income",
            amountCents: 50000 // +€500
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashWithdrawal,
            transactionDate: new DateTime(year, 3, 1),
            description: "Expense",
            amountCents: -30000 // -€300
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        // Total: €1,000 + €500 - €300 = €1,200
        Assert.Equal(150000, _viewModel.TotalReceitas); // €1,500
        Assert.Equal(30000, _viewModel.TotalDespesas);  // €300
        Assert.Equal(120000, _viewModel.SaldoTotal);     // €1,200
    }

    [Fact]
    public async Task LoadBalancoByDateRange_FiltersManualTransactionsCorrectly()
    {
        // Arrange
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(2025, 1, 15),
            description: "January deposit",
            amountCents: 10000
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(2025, 2, 15),
            description: "February deposit",
            amountCents: 20000
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(2025, 3, 15),
            description: "March deposit",
            amountCents: 30000
        );

        // Act - Load only February
        var startDate = new DateTime(2025, 2, 1);
        var endDate = new DateTime(2025, 2, 28);
        await _viewModel.LoadBalancoByDateRangeAsync(startDate, endDate);

        // Assert
        Assert.Single(_viewModel.BalancoItems);
        Assert.Equal("February deposit", _viewModel.BalancoItems.First().TipoEvento);
        Assert.Equal(20000, _viewModel.TotalReceitas);
    }

    [Fact]
    public async Task LoadBalanco_VoidedManualTransaction_NotIncluded()
    {
        // Arrange
        var year = 2025;
        
        var transaction = await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(year, 1, 1),
            description: "To be voided",
            amountCents: 10000
        );

        // Void the transaction
        await _transactionService.VoidTransactionAsync(transaction.ID, "Test void");

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        Assert.Empty(_viewModel.BalancoItems);
        Assert.Equal(0, _viewModel.TotalReceitas);
        Assert.Equal(0, _viewModel.SaldoTotal);
    }

    [Fact]
    public async Task LoadBalanco_PersonLinkedManualTransaction_ShowsPersonName()
    {
        // Arrange
        var year = 2025;
        var person = new Person { NomeCompleto = "João Silva", Status = PersonStatus.Socio };
        _context.Persons.Add(person);
        await _context.SaveChangesAsync();

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(year, 1, 1),
            description: "Donation from member",
            amountCents: 5000,
            personId: person.ID
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert
        var item = _viewModel.BalancoItems.First();
        Assert.Equal("João Silva", item.PersonNome);
    }

    [Fact]
    public async Task LoadBalanco_ChronologicalOrder_ManualTransactionsInCorrectSequence()
    {
        // Arrange
        var year = 2025;
        
        // Add transactions in mixed order
        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashDeposit,
            transactionDate: new DateTime(year, 3, 1),
            description: "March",
            amountCents: 1000
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.InitialBalance,
            transactionDate: new DateTime(year, 1, 1),
            description: "January",
            amountCents: 1000
        );

        await _transactionService.CreateManualTransactionAsync(
            type: TransactionType.CashWithdrawal,
            transactionDate: new DateTime(year, 2, 1),
            description: "February",
            amountCents: -1000
        );

        // Act
        await _viewModel.LoadBalancoAsync(year);

        // Assert - Should be ordered by date (chronologically)
        var items = _viewModel.BalancoItems.OrderBy(i => i.DataEvento).ToList();
        Assert.Equal("January", items[0].TipoEvento);
        Assert.Equal("February", items[1].TipoEvento);
        Assert.Equal("March", items[2].TipoEvento);
    }
}
