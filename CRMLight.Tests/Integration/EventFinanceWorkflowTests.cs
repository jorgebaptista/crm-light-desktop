using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests validating event financial calculations including participant income and lancamento movements.
/// Tests ensure that event finances reflect all income sources (participants + additional) and expenses correctly.
/// </summary>
public class EventFinanceWorkflowTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;

    public EventFinanceWorkflowTests()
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
    /// Test: Participant registrations are included in event income calculations
    /// </summary>
    [Fact]
    public async Task GetEventFinances_IncludesParticipantIncome()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var personRepo = new GenericRepository<Person>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);
        var personService = new PersonService(personRepo, _dbContext, NullLogger<PersonService>.Instance);

        var evento = await eventoService.AddEventoAsync(new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Training",
            DataEvento = DateTime.Today,
            PrecoSocio = 5000, // €50 for members
            PrecoCliente = 7500 // €75 for clients
        });

        var socio = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "Maria Silva",
            Status = PersonStatus.Socio,
            Email = "maria@example.com"
        });

        var cliente = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "João Costa",
            Status = PersonStatus.Cliente,
            Email = "joao@example.com"
        });

        // Act: Add participants
        await eventoService.AddPersonParticipantAsync(evento.ID, socio.ID);
        await eventoService.AddPersonParticipantAsync(evento.ID, cliente.ID);

        var finances = await eventoService.GetEventFinancesAsync(evento.ID);

        // Assert: Participant income includes both member and client prices
        Assert.Equal(5000 + 7500, finances.ParticipantIncomeCents);
        Assert.Equal(0, finances.AdditionalIncomeCents);
        Assert.Equal(5000 + 7500, finances.TotalIncomeCents);
        Assert.Equal(0, finances.TotalExpensesCents);
        Assert.Equal(5000 + 7500, finances.NetBalanceCents);
    }

    /// <summary>
    /// Test: Lancamento income and expenses are included in event finances
    /// </summary>
    [Fact]
    public async Task GetEventFinances_IncludesLancamentoMovements()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);

        var evento = await eventoService.AddEventoAsync(new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Training",
            DataEvento = DateTime.Today,
            PrecoSocio = 5000,
            PrecoCliente = 7500
        });

        // Act: Add lancamentos (additional income and expenses)
        await eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Sponsorship",
            Receita = 10000, // €100 additional income
            Despesa = 0,
            DataLancamento = DateTime.Today
        });

        await eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Venue Rental",
            Receita = 0,
            Despesa = 15000, // €150 expense
            DataLancamento = DateTime.Today
        });

        var finances = await eventoService.GetEventFinancesAsync(evento.ID);

        // Assert: Lancamento movements are included
        Assert.Equal(0, finances.ParticipantIncomeCents);
        Assert.Equal(10000, finances.AdditionalIncomeCents);
        Assert.Equal(10000, finances.TotalIncomeCents);
        Assert.Equal(15000, finances.TotalExpensesCents);
        Assert.Equal(10000 - 15000, finances.NetBalanceCents);
    }

    /// <summary>
    /// Test: Event finances combine participant income and lancamento movements correctly
    /// </summary>
    [Fact]
    public async Task GetEventFinances_CombinesAllIncomeSources()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var personRepo = new GenericRepository<Person>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);
        var personService = new PersonService(personRepo, _dbContext, NullLogger<PersonService>.Instance);

        var evento = await eventoService.AddEventoAsync(new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Training",
            DataEvento = DateTime.Today,
            PrecoSocio = 5000,
            PrecoCliente = 7500
        });

        var socio = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "Maria Silva",
            Status = PersonStatus.Socio,
            Email = "maria@example.com"
        });

        // Act: Add participant and lancamentos
        await eventoService.AddPersonParticipantAsync(evento.ID, socio.ID);

        await eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Sponsorship",
            Receita = 10000,
            Despesa = 0,
            DataLancamento = DateTime.Today
        });

        await eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Equipment",
            Receita = 0,
            Despesa = 8000,
            DataLancamento = DateTime.Today
        });

        var finances = await eventoService.GetEventFinancesAsync(evento.ID);

        // Assert: All income sources are combined correctly
        Assert.Equal(5000, finances.ParticipantIncomeCents); // Participant
        Assert.Equal(10000, finances.AdditionalIncomeCents); // Lancamento income
        Assert.Equal(15000, finances.TotalIncomeCents); // Total
        Assert.Equal(8000, finances.TotalExpensesCents);
        Assert.Equal(7000, finances.NetBalanceCents); // 15000 - 8000
    }

    /// <summary>
    /// Test: Voiding participant removes their income from event finances
    /// </summary>
    [Fact]
    public async Task GetEventFinances_VoidedParticipantNotIncluded()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var personRepo = new GenericRepository<Person>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var receiptService = new ReceiptService(_dbContext, null!, transactionService);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, receiptService, NullLogger<EventoService>.Instance);
        var personService = new PersonService(personRepo, _dbContext, NullLogger<PersonService>.Instance);

        var evento = await eventoService.AddEventoAsync(new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Training",
            DataEvento = DateTime.Today,
            PrecoSocio = 5000,
            PrecoCliente = 7500
        });

        var socio1 = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "Maria Silva",
            Status = PersonStatus.Socio,
            Email = "maria@example.com"
        });

        var socio2 = await personService.AddPersonAsync(new Person
        {
            NomeCompleto = "Ana Costa",
            Status = PersonStatus.Socio,
            Email = "ana@example.com"
        });

        var participant1 = await eventoService.AddPersonParticipantAsync(evento.ID, socio1.ID);
        var participant2 = await eventoService.AddPersonParticipantAsync(evento.ID, socio2.ID);

        // Act: Void one participant
        await eventoService.VoidPersonParticipantAsync(participant1.Id, "Cancelled registration");

        var finances = await eventoService.GetEventFinancesAsync(evento.ID);

        // Assert: Only non-voided participant income is included
        Assert.Equal(5000, finances.ParticipantIncomeCents); // Only socio2
        Assert.Equal(5000, finances.TotalIncomeCents);
        Assert.Equal(5000, finances.NetBalanceCents);
    }

    /// <summary>
    /// Test: Voiding lancamento removes it from event finances
    /// </summary>
    [Fact]
    public async Task GetEventFinances_VoidedLancamentoNotIncluded()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var receiptService = new ReceiptService(_dbContext, null!, transactionService);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, receiptService, NullLogger<EventoService>.Instance);

        var evento = await eventoService.AddEventoAsync(new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Training",
            DataEvento = DateTime.Today,
            PrecoSocio = 5000,
            PrecoCliente = 7500
        });

        var lancamento1 = await eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Sponsorship",
            Receita = 10000,
            Despesa = 0,
            DataLancamento = DateTime.Today
        });

        var lancamento2 = await eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Equipment",
            Receita = 0,
            Despesa = 8000,
            DataLancamento = DateTime.Today
        });

        // Act: Void one lancamento
        await eventoService.VoidLancamentoAsync(lancamento1.ID, "Sponsorship cancelled");

        var finances = await eventoService.GetEventFinancesAsync(evento.ID);

        // Assert: Voided lancamento not included
        Assert.Equal(0, finances.AdditionalIncomeCents); // Sponsorship voided
        Assert.Equal(8000, finances.TotalExpensesCents); // Equipment still counted
        Assert.Equal(-8000, finances.NetBalanceCents);
    }

    /// <summary>
    /// Test: Deleting lancamento removes associated transactions and updates finances
    /// </summary>
    [Fact]
    public async Task DeleteLancamento_DeletesTransactionsAndUpdatesFinances()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);

        var evento = await eventoService.AddEventoAsync(new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Training",
            DataEvento = DateTime.Today,
            PrecoSocio = 5000,
            PrecoCliente = 7500
        });

        var lancamento = await eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Equipment",
            Receita = 0,
            Despesa = 8000,
            DataLancamento = DateTime.Today
        });

        // Verify transaction was created
        var transactionsBefore = await _dbContext.Set<Transaction>()
            .Where(t => t.EventoLancamentoId == lancamento.ID)
            .ToListAsync();
        Assert.Single(transactionsBefore);

        // Act: Delete lancamento
        await eventoService.DeleteLancamentoAsync(lancamento.ID);

        // Assert: Transaction is also deleted
        var transactionsAfter = await _dbContext.Set<Transaction>()
            .Where(t => t.EventoLancamentoId == lancamento.ID)
            .ToListAsync();
        Assert.Empty(transactionsAfter);

        // Assert: Finances updated
        var finances = await eventoService.GetEventFinancesAsync(evento.ID);
        Assert.Equal(0, finances.TotalExpensesCents);
        Assert.Equal(0, finances.NetBalanceCents);
    }

    /// <summary>
    /// Test: Lancamentos with both income and expense create two transactions
    /// </summary>
    [Fact]
    public async Task AddLancamento_WithBothIncomeAndExpense_CreatesTwoTransactions()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);

        var evento = await eventoService.AddEventoAsync(new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Training",
            DataEvento = DateTime.Today,
            PrecoSocio = 5000,
            PrecoCliente = 7500
        });

        // Act: Add lancamento with both income and expense
        var lancamento = await eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Complex Transaction",
            Receita = 10000, // €100 income
            Despesa = 3000,  // €30 expense
            DataLancamento = DateTime.Today
        });

        // Assert: Two transactions created (one for income, one for expense)
        var transactions = await _dbContext.Set<Transaction>()
            .Where(t => t.EventoLancamentoId == lancamento.ID)
            .ToListAsync();
        Assert.Equal(2, transactions.Count);

        var incomeTransaction = transactions.First(t => t.Type == TransactionType.EventIncome);
        var expenseTransaction = transactions.First(t => t.Type == TransactionType.EventExpense);

        Assert.Equal(10000, incomeTransaction.IncomeCents);
        Assert.Equal(0, incomeTransaction.ExpenseCents);
        Assert.Equal(0, expenseTransaction.IncomeCents);
        Assert.Equal(3000, expenseTransaction.ExpenseCents);

        // Assert: Finances reflect both
        var finances = await eventoService.GetEventFinancesAsync(evento.ID);
        Assert.Equal(10000, finances.AdditionalIncomeCents);
        Assert.Equal(3000, finances.TotalExpensesCents);
        Assert.Equal(7000, finances.NetBalanceCents);
    }
}
