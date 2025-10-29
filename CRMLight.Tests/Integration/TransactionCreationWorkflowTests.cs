using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests validating that transactions are ALWAYS created for financial operations,
/// even when no receipt is generated.
/// 
/// CRITICAL REQUIREMENT: Every financial operation must create a Transaction record for
/// accurate balance tracking and financial reporting.
/// 
/// These tests verify workflows documented in USER_WORKFLOWS.md:
/// - Workflow 4.3: Event Participants (transaction created even without receipt)
/// - Workflow 4.5: Event Lancamentos (1 or 2 transactions depending on income/expense)
/// - Workflow 5.5: Equipment Sales (transaction created even without receipt)
/// </summary>
public class TransactionCreationWorkflowTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;

    public TransactionCreationWorkflowTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Test: Event Participant transaction is ALWAYS created even without receipt
    /// Workflow: USER_WORKFLOWS.md - Workflow 4.3 (Event Participants)
    /// Critical: Balance must reflect all participant fees regardless of receipt
    /// </summary>
    [Fact]
    public async Task EventParticipant_AlwaysCreatesTransaction_EvenWithoutReceipt()
    {
        // Arrange: Create event and person
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var receiptRepo = new GenericRepository<Receipt>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var receiptService = new ReceiptService(_dbContext, receiptRepo, transactionService);

        var eventoService = new EventoService(
            eventoRepo,
            _dbContext,
            transactionService,
            receiptService
        );

        var evento = await eventoRepo.CreateAsync(new Evento
        {
            NomeEvento = "Test Trail Run",
            TipoEvento = "Trail",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,  // €10.00 for members
            PrecoCliente = 1500  // €15.00 for non-members
        });

        var person = new Person
        {
            NomeCompleto = "Maria Santos",
            Status = PersonStatus.Socio,  // Member status → should pay member price
            Email = "maria@test.com"
        };
        _dbContext.Set<Person>().Add(person);
        await _dbContext.SaveChangesAsync();

        // Act: Add participant WITHOUT receipt
        var participant = await eventoService.AddPersonParticipantAsync(evento.ID, person.ID, receipt: null);

        // Assert: Transaction MUST exist (even without receipt!)
        var transaction = await _dbContext.Set<Transaction>()
            .FirstOrDefaultAsync(t => t.EventoId == evento.ID && t.PersonId == person.ID);

        Assert.NotNull(transaction);
        Assert.Equal(TransactionType.EventIncome, transaction.Type);
        Assert.Equal(1000, transaction.IncomeCents);  // Member price
        Assert.Equal(0, transaction.ExpenseCents);
        Assert.Null(participant.ReceiptId);  // NO receipt
        Assert.Equal(transaction.ID, participant.TransactionId);  // But transaction exists!
        Assert.Contains("Maria Santos", transaction.Description);
    }

    /// <summary>
    /// Test: Event Lancamento (Income Only) always creates transaction
    /// Workflow: USER_WORKFLOWS.md - Workflow 4.5 (Event Financial Movement - Income)
    /// </summary>
    [Fact]
    public async Task EventLancamento_IncomeOnly_AlwaysCreatesTransaction()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var receiptRepo = new GenericRepository<Receipt>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var receiptService = new ReceiptService(_dbContext, receiptRepo, transactionService);

        var eventoService = new EventoService(
            eventoRepo,
            _dbContext,
            transactionService,
            receiptService
        );

        var evento = await eventoRepo.CreateAsync(new Evento
        {
            NomeEvento = "Test Event",
            DataEvento = DateTime.Today
        });

        // Act: Create lancamento with income only (no expense)
        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Sponsor Donation",
            Receita = 5000,  // €50.00 income
            Despesa = 0,     // No expense
            DataLancamento = DateTime.Today
        };
        var created = await eventoService.AddLancamentoAsync(lancamento);

        // Assert: ONE transaction created (EventIncome)
        var transactions = await _dbContext.Set<Transaction>()
            .Where(t => t.EventoLancamentoId == created.ID)
            .ToListAsync();

        Assert.Single(transactions);
        var transaction = transactions[0];
        Assert.Equal(TransactionType.EventIncome, transaction.Type);
        Assert.Equal(5000, transaction.IncomeCents);
        Assert.Equal(0, transaction.ExpenseCents);
        Assert.Equal(evento.ID, transaction.EventoId);
        Assert.Contains("Sponsor Donation", transaction.Description);
    }

    /// <summary>
    /// Test: Event Lancamento (Expense Only) always creates transaction
    /// Workflow: USER_WORKFLOWS.md - Workflow 4.5 (Event Financial Movement - Expense)
    /// </summary>
    [Fact]
    public async Task EventLancamento_ExpenseOnly_AlwaysCreatesTransaction()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var receiptRepo = new GenericRepository<Receipt>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var receiptService = new ReceiptService(_dbContext, receiptRepo, transactionService);

        var eventoService = new EventoService(
            eventoRepo,
            _dbContext,
            transactionService,
            receiptService
        );

        var evento = await eventoRepo.CreateAsync(new Evento
        {
            NomeEvento = "Test Event",
            DataEvento = DateTime.Today
        });

        // Act: Create lancamento with expense only (no income)
        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Venue Rental",
            Receita = 0,      // No income
            Despesa = 15000,  // €150.00 expense
            DataLancamento = DateTime.Today
        };
        var created = await eventoService.AddLancamentoAsync(lancamento);

        // Assert: ONE transaction created (EventExpense)
        var transactions = await _dbContext.Set<Transaction>()
            .Where(t => t.EventoLancamentoId == created.ID)
            .ToListAsync();

        Assert.Single(transactions);
        var transaction = transactions[0];
        Assert.Equal(TransactionType.EventExpense, transaction.Type);
        Assert.Equal(0, transaction.IncomeCents);
        Assert.Equal(15000, transaction.ExpenseCents);
        Assert.Equal(evento.ID, transaction.EventoId);
        Assert.Contains("Venue Rental", transaction.Description);
    }

    /// <summary>
    /// Test: Event Lancamento with BOTH income and expense creates TWO transactions
    /// Workflow: USER_WORKFLOWS.md - Workflow 4.5 (Event Financial Movement - Both)
    /// Critical: Must preserve both amounts separately (not net them)
    /// </summary>
    [Fact]
    public async Task EventLancamento_BothIncomeAndExpense_CreatesTwoTransactions()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var receiptRepo = new GenericRepository<Receipt>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var receiptService = new ReceiptService(_dbContext, receiptRepo, transactionService);

        var eventoService = new EventoService(
            eventoRepo,
            _dbContext,
            transactionService,
            receiptService
        );

        var evento = await eventoRepo.CreateAsync(new Evento
        {
            NomeEvento = "Test Event",
            DataEvento = DateTime.Today
        });

        // Act: Create lancamento with BOTH income AND expense
        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Bar Sales & Restocking",
            Receita = 8000,   // €80.00 income from sales
            Despesa = 3000,   // €30.00 expense for restocking
            DataLancamento = DateTime.Today,
            Detalhes = "Net profit: €50"
        };
        var created = await eventoService.AddLancamentoAsync(lancamento);

        // Assert: TWO transactions created (one income, one expense)
        var transactions = await _dbContext.Set<Transaction>()
            .Where(t => t.EventoLancamentoId == created.ID)
            .OrderBy(t => t.Type)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);

        // First transaction: EventExpense
        var expenseTransaction = transactions[0];
        Assert.Equal(TransactionType.EventExpense, expenseTransaction.Type);
        Assert.Equal(0, expenseTransaction.IncomeCents);
        Assert.Equal(3000, expenseTransaction.ExpenseCents);
        Assert.Contains("Bar Sales & Restocking", expenseTransaction.Description);

        // Second transaction: EventIncome
        var incomeTransaction = transactions[1];
        Assert.Equal(TransactionType.EventIncome, incomeTransaction.Type);
        Assert.Equal(8000, incomeTransaction.IncomeCents);
        Assert.Equal(0, incomeTransaction.ExpenseCents);
        Assert.Contains("Bar Sales & Restocking", incomeTransaction.Description);
    }

    /// <summary>
    /// Test: Equipment Sale transaction is ALWAYS created even without receipt
    /// Workflow: USER_WORKFLOWS.md - Workflow 5.5 (Equipment Sale)
    /// Critical: Balance must reflect all sales regardless of receipt
    /// </summary>
    [Fact]
    public async Task EquipmentSale_AlwaysCreatesTransaction_EvenWithoutReceipt()
    {
        // Arrange: Create equipment item
        var transactionService = new TransactionService(_dbContext);

        var equipmentService = new EquipmentService(
            _dbContext,
            transactionService
        );

        var item = new EquipmentItem
        {
            Name = "Club T-Shirt",
            DefaultPriceCents = 2500,  // €25.00
            PriceSocioCents = 2000,    // €20.00 for members
            PriceClienteCents = 2500,
            InitialStock = 100
        };
        _dbContext.Set<EquipmentItem>().Add(item);

        var person = new Person
        {
            NomeCompleto = "João Silva",
            Status = PersonStatus.Socio,
            Email = "joao@test.com"
        };
        _dbContext.Set<Person>().Add(person);
        await _dbContext.SaveChangesAsync();

        // Act: Record sale WITHOUT receipt
        var sale = await equipmentService.AddSaleAsync(new EquipmentSale
        {
            ItemId = item.ID,
            PersonId = person.ID,
            Quantity = 2,
            UnitPriceCents = 2000,  // Member price
            When = DateTime.Today
        });

        // Assert: Transaction MUST exist (even without receipt!)
        var transaction = await _dbContext.Set<Transaction>()
            .FirstOrDefaultAsync(t => t.EquipmentSaleId == sale.ID);

        Assert.NotNull(transaction);
        Assert.Equal(TransactionType.EquipmentSale, transaction.Type);
        Assert.Equal(4000, transaction.IncomeCents);  // 2 shirts × €20
        Assert.Equal(0, transaction.ExpenseCents);
        Assert.Equal(person.ID, transaction.PersonId);
        Assert.Contains("Club T-Shirt", transaction.Description);
        Assert.Null(sale.ReceiptId);  // NO receipt
    }

    /// <summary>
    /// Test: Equipment Sale with zero price does NOT create transaction
    /// Edge case: Free items (promotional giveaways) shouldn't affect balance
    /// </summary>
    [Fact]
    public async Task EquipmentSale_ZeroPrice_DoesNotCreateTransaction()
    {
        // Arrange
        var transactionService = new TransactionService(_dbContext);

        var equipmentService = new EquipmentService(
            _dbContext,
            transactionService
        );

        var item = new EquipmentItem
        {
            Name = "Free Sticker",
            DefaultPriceCents = 0,
            InitialStock = 500
        };
        _dbContext.Set<EquipmentItem>().Add(item);

        var person = new Person
        {
            NomeCompleto = "Ana Costa",
            Status = PersonStatus.Cliente
        };
        _dbContext.Set<Person>().Add(person);
        await _dbContext.SaveChangesAsync();

        // Act: Record free item sale
        var sale = await equipmentService.AddSaleAsync(new EquipmentSale
        {
            ItemId = item.ID,
            PersonId = person.ID,
            Quantity = 5,
            UnitPriceCents = 0,  // FREE
            When = DateTime.Today
        });

        // Assert: NO transaction created (free item)
        var transaction = await _dbContext.Set<Transaction>()
            .FirstOrDefaultAsync(t => t.EquipmentSaleId == sale.ID);

        Assert.Null(transaction);  // Free items don't create transactions
    }

    /// <summary>
    /// Test: Voiding transactions marks them as voided but preserves them for audit
    /// Workflow: USER_WORKFLOWS.md - All void workflows
    /// Critical: Never hard-delete financial records
    /// </summary>
    [Fact]
    public async Task VoidingTransactions_MarksAsVoided_PreservesForAudit()
    {
        // Arrange: Create a transaction
        var transactionService = new TransactionService(_dbContext);

        var person = new Person
        {
            NomeCompleto = "Test Person",
            Status = PersonStatus.Socio
        };
        _dbContext.Set<Person>().Add(person);
        await _dbContext.SaveChangesAsync();

        var transaction = new Transaction
        {
            TransactionDate = DateTime.Today,
            Type = TransactionType.QuotaPayment,
            IncomeCents = 3000,
            ExpenseCents = 0,
            PersonId = person.ID,
            Description = "Annual Fee 2025"
        };
        await transactionService.CreateTransactionAsync(transaction);

        // Act: Void the transaction
        await transactionService.VoidTransactionAsync(transaction.ID, "Test voiding");

        // Assert: Transaction still exists but marked as voided
        var voided = await _dbContext.Set<Transaction>().FindAsync(transaction.ID);
        Assert.NotNull(voided);
        Assert.True(voided.IsVoided);
        Assert.NotNull(voided.VoidedAt);
        Assert.Equal("Test voiding", voided.VoidedReason);

        // Assert: Transaction NOT included in balance calculations
        var activeTransactions = await _dbContext.Set<Transaction>()
            .Where(t => !t.IsVoided && t.PersonId == person.ID)
            .ToListAsync();
        Assert.Empty(activeTransactions);  // Voided transactions excluded
    }

    /// <summary>
    /// Test: Adding duplicate participant returns existing record without throwing exception
    /// Workflow: Idempotent behavior for AddPersonParticipantAsync
    /// Critical: Multiple calls should not fail or create duplicate records
    /// </summary>
    [Fact]
    public async Task AddPersonParticipantAsync_DuplicateParticipant_ReturnsExisting_DoesNotThrow()
    {
        // Arrange: Create event and person
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var receiptRepo = new GenericRepository<Receipt>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var receiptService = new ReceiptService(_dbContext, receiptRepo, transactionService);

        var eventoService = new EventoService(
            eventoRepo,
            _dbContext,
            transactionService,
            receiptService
        );

        var evento = await eventoRepo.CreateAsync(new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Trail",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,
            PrecoCliente = 1500
        });

        var person = new Person
        {
            NomeCompleto = "John Doe",
            Status = PersonStatus.Socio,
            Email = "john@example.com"
        };
        _dbContext.Set<Person>().Add(person);
        await _dbContext.SaveChangesAsync();

        // Act: Add participant first time
        var firstParticipant = await eventoService.AddPersonParticipantAsync(evento.ID, person.ID, receipt: null);
        Assert.NotNull(firstParticipant);
        Assert.Equal(evento.ID, firstParticipant.EventoId);
        Assert.Equal(person.ID, firstParticipant.PersonId);
        Assert.False(firstParticipant.IsVoided);

        // Get initial participant count and transaction count
        var initialParticipantCount = await _dbContext.Set<EventoPerson>()
            .CountAsync(ep => ep.EventoId == evento.ID && ep.PersonId == person.ID && !ep.IsVoided);
        var initialTransactionCount = await _dbContext.Set<Transaction>()
            .CountAsync(t => t.EventoId == evento.ID && t.PersonId == person.ID && !t.IsVoided);

        // Act: Add same participant again (should not throw, should return existing)
        var secondParticipant = await eventoService.AddPersonParticipantAsync(evento.ID, person.ID, receipt: null);

        // Assert: No exception thrown
        Assert.NotNull(secondParticipant);

        // Assert: Same participant returned (by ID)
        Assert.Equal(firstParticipant.Id, secondParticipant.Id);

        // Assert: No duplicate participant record created
        var finalParticipantCount = await _dbContext.Set<EventoPerson>()
            .CountAsync(ep => ep.EventoId == evento.ID && ep.PersonId == person.ID && !ep.IsVoided);
        Assert.Equal(initialParticipantCount, finalParticipantCount); // Count unchanged

        // Assert: No duplicate transaction created
        var finalTransactionCount = await _dbContext.Set<Transaction>()
            .CountAsync(t => t.EventoId == evento.ID && t.PersonId == person.ID && !t.IsVoided);
        Assert.Equal(initialTransactionCount, finalTransactionCount); // Count unchanged
    }
}
