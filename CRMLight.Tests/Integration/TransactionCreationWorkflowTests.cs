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
public partial class TransactionCreationWorkflowTests : IDisposable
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

    /// <summary>
    /// Test: GetAvailableEventosForPersonAsync filters out events where person is already registered
    /// Workflow: Prevents duplicate registrations by showing only events person is NOT in
    /// Critical: UI should only show events where person can be added
    /// </summary>
    [Fact]
    public async Task GetAvailableEventosForPersonAsync_FiltersOutEventsWherePersonIsRegistered()
    {
        // Arrange: Create events and person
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

        var evento1 = await eventoRepo.CreateAsync(new Evento
        {
            NomeEvento = "Event 1",
            TipoEvento = "Trail",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,
            PrecoCliente = 1500
        });

        var evento2 = await eventoRepo.CreateAsync(new Evento
        {
            NomeEvento = "Event 2",
            TipoEvento = "Race",
            DataEvento = DateTime.Today.AddDays(7),
            PrecoSocio = 2000,
            PrecoCliente = 2500
        });

        var evento3 = await eventoRepo.CreateAsync(new Evento
        {
            NomeEvento = "Event 3",
            TipoEvento = "Training",
            DataEvento = DateTime.Today.AddDays(14),
            PrecoSocio = 500,
            PrecoCliente = 1000
        });

        var person = new Person
        {
            NomeCompleto = "Test Person",
            Status = PersonStatus.Socio,
            Email = "test@example.com"
        };
        _dbContext.Set<Person>().Add(person);
        await _dbContext.SaveChangesAsync();

        // Act: Get available events before any registration
        var availableBefore = await eventoService.GetAvailableEventosForPersonAsync(person.ID);

        // Assert: All 3 events should be available
        Assert.Equal(3, availableBefore.Count);
        Assert.Contains(availableBefore, e => e.ID == evento1.ID);
        Assert.Contains(availableBefore, e => e.ID == evento2.ID);
        Assert.Contains(availableBefore, e => e.ID == evento3.ID);

        // Act: Register person for Event 1
        await eventoService.AddPersonParticipantAsync(evento1.ID, person.ID, receipt: null);

        // Act: Get available events after registering for Event 1
        var availableAfterOne = await eventoService.GetAvailableEventosForPersonAsync(person.ID);

        // Assert: Only Events 2 and 3 should be available (Event 1 filtered out)
        Assert.Equal(2, availableAfterOne.Count);
        Assert.DoesNotContain(availableAfterOne, e => e.ID == evento1.ID); // Event 1 excluded
        Assert.Contains(availableAfterOne, e => e.ID == evento2.ID);
        Assert.Contains(availableAfterOne, e => e.ID == evento3.ID);

        // Act: Register person for Event 2
        await eventoService.AddPersonParticipantAsync(evento2.ID, person.ID, receipt: null);

        // Act: Get available events after registering for Events 1 and 2
        var availableAfterTwo = await eventoService.GetAvailableEventosForPersonAsync(person.ID);

        // Assert: Only Event 3 should be available
        Assert.Single(availableAfterTwo);
        Assert.DoesNotContain(availableAfterTwo, e => e.ID == evento1.ID);
        Assert.DoesNotContain(availableAfterTwo, e => e.ID == evento2.ID);
        Assert.Contains(availableAfterTwo, e => e.ID == evento3.ID);

        // Act: Register person for Event 3
        await eventoService.AddPersonParticipantAsync(evento3.ID, person.ID, receipt: null);

        // Act: Get available events after registering for all events
        var availableAfterAll = await eventoService.GetAvailableEventosForPersonAsync(person.ID);

        // Assert: No events should be available (person is in all of them)
        Assert.Empty(availableAfterAll);
    }

    /// <summary>
    /// Test: GetAvailableEventosForPersonAsync includes events with voided participants
    /// Workflow: If a participant was voided, they can be re-added to the event
    /// Critical: Voided participants should not block re-registration
    /// </summary>
    [Fact]
    public async Task GetAvailableEventosForPersonAsync_IncludesEventsWithVoidedParticipants()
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
            NomeCompleto = "Test Person",
            Status = PersonStatus.Socio,
            Email = "test@example.com"
        };
        _dbContext.Set<Person>().Add(person);
        await _dbContext.SaveChangesAsync();

        // Act: Register person for event
        var participant = await eventoService.AddPersonParticipantAsync(evento.ID, person.ID, receipt: null);

        // Assert: Event should NOT be available (person is registered)
        var availableBefore = await eventoService.GetAvailableEventosForPersonAsync(person.ID);
        Assert.Empty(availableBefore);

        // Act: Void the participant
        await eventoService.VoidPersonParticipantAsync(participant.Id, "Test voiding");

        // Act: Get available events after voiding
        var availableAfterVoid = await eventoService.GetAvailableEventosForPersonAsync(person.ID);

        // Assert: Event should be available again (voided participants don't count)
        Assert.Single(availableAfterVoid);
        Assert.Contains(availableAfterVoid, e => e.ID == evento.ID);
    }

    /// <summary>
    /// Test: Transaction is created directly for quota payment (simulating "skip receipt" scenario)
    /// Workflow: When user skips receipt generation, a transaction MUST still be created
    /// Critical: Balance calculations depend on transactions, not receipts
    /// This tests the scenario where:
    /// - User creates new Socio or promotes Cliente to Socio
    /// - User opts to skip receipt generation
    /// - System MUST still create a Transaction for the quota payment
    /// </summary>
    [Fact]
    public async Task QuotaPayment_WithoutReceipt_TransactionMustBeCreated()
    {
        // Arrange: Create a person (simulating promotion to Socio without receipt)
        var transactionService = new TransactionService(_dbContext);
        var personService = new PersonService(
            new GenericRepository<Person>(_dbContext),
            _dbContext,
            NullLogger<PersonService>.Instance);

        // Create a Cliente that will be promoted to Socio
        var cliente = new Person
        {
            NomeCompleto = "João Silva",
            Status = PersonStatus.Cliente,
            Email = "joao@test.com"
        };
        _dbContext.Set<Person>().Add(cliente);
        await _dbContext.SaveChangesAsync();

        // Promote to Socio (this sets membership fields but doesn't create transaction)
        var promotedPerson = await personService.PromoteToSocioAsync(
            cliente.ID,
            dataAdesao: DateTime.Today,
            tipoQuota: TipoQuota.Anual,
            valorQuotasCustom: 3000  // €30.00
        );

        // ====================================================================
        // THIS IS THE CRITICAL PART: Simulating what UI does when "skip receipt" is ON
        // The UI must STILL create a transaction even without generating a receipt
        // ====================================================================

        // Simulate: Create transaction without receipt (skip receipt scenario)
        var quotaTransaction = new Transaction
        {
            TransactionDate = DateTime.Today,
            Type = TransactionType.QuotaPayment,
            Description = "Quota Anual 2025",
            IncomeCents = 3000,  // Same as quota amount
            ExpenseCents = 0,
            ReceiptId = null,  // No receipt - this is the "skip receipt" case!
            PersonId = promotedPerson.ID,
            Notes = "Skip receipt generation",  // UI adds this note
            IsProjected = false,
            CreatedUtc = DateTime.UtcNow,
            ModifiedUtc = DateTime.UtcNow
        };
        await transactionService.CreateTransactionAsync(quotaTransaction);

        // Assert: Transaction exists for balance calculations
        var transactions = await _dbContext.Set<Transaction>()
            .Where(t => t.PersonId == promotedPerson.ID && !t.IsVoided)
            .ToListAsync();

        Assert.Single(transactions);
        Assert.Equal(TransactionType.QuotaPayment, transactions[0].Type);
        Assert.Equal(3000, transactions[0].IncomeCents);
        Assert.Null(transactions[0].ReceiptId);  // No receipt linked!
        Assert.Contains("Skip receipt", transactions[0].Notes ?? "");

        // Assert: Balance service can see this transaction
        var balancoService = new BalancoService(transactionService, _dbContext, null);
        var balance = await balancoService.GetBalancoAnualAsync(DateTime.Today.Year);

        var quotaItems = balance.Where(b => b.TransactionType == TransactionType.QuotaPayment).ToList();
        Assert.True(
            quotaItems.Sum(i => i.Receitas) >= 3000,
            "Balance must include quota payment even without receipt");
    }

    /// <summary>
    /// Test: Multiple quota payments without receipts all appear in balance
    /// Workflow: Verifies that skipping receipts doesn't break cumulative balance
    /// </summary>
    [Fact]
    public async Task MultipleQuotaPayments_WithoutReceipts_AllAppearInBalance()
    {
        // Arrange: Create multiple socios without receipts
        var transactionService = new TransactionService(_dbContext);

        var person1 = new Person { NomeCompleto = "Socio 1", Status = PersonStatus.Socio };
        var person2 = new Person { NomeCompleto = "Socio 2", Status = PersonStatus.Socio };
        var person3 = new Person { NomeCompleto = "Socio 3", Status = PersonStatus.Socio };
        _dbContext.Set<Person>().AddRange(person1, person2, person3);
        await _dbContext.SaveChangesAsync();

        // Create quota transactions without receipts
        await transactionService.CreateTransactionAsync(new Transaction
        {
            TransactionDate = DateTime.Today,
            Type = TransactionType.QuotaPayment,
            Description = "Quota Anual - Socio 1",
            IncomeCents = 3000,
            PersonId = person1.ID,
            ReceiptId = null,
            Notes = "Skip receipt generation"
        });

        await transactionService.CreateTransactionAsync(new Transaction
        {
            TransactionDate = DateTime.Today,
            Type = TransactionType.QuotaPayment,
            Description = "Quota Semestral - Socio 2",
            IncomeCents = 1500,
            PersonId = person2.ID,
            ReceiptId = null,
            Notes = "Skip receipt generation"
        });

        await transactionService.CreateTransactionAsync(new Transaction
        {
            TransactionDate = DateTime.Today,
            Type = TransactionType.QuotaPayment,
            Description = "Quota Anual - Socio 3",
            IncomeCents = 3000,
            PersonId = person3.ID,
            ReceiptId = null,
            Notes = "Skip receipt generation"
        });

        // Assert: All transactions exist
        var allTransactions = await _dbContext.Set<Transaction>()
            .Where(t => t.Type == TransactionType.QuotaPayment && !t.IsVoided)
            .ToListAsync();
        Assert.Equal(3, allTransactions.Count);

        // Assert: Balance shows total income
        var balancoService = new BalancoService(transactionService, _dbContext, null);
        var balance = await balancoService.GetBalancoAnualAsync(DateTime.Today.Year);

        var totalQuotaIncome = balance
            .Where(b => b.TransactionType == TransactionType.QuotaPayment)
            .Sum(b => b.Receitas);

        Assert.Equal(7500, totalQuotaIncome);  // 3000 + 1500 + 3000
    }
}