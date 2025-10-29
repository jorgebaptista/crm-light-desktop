using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests for GetEventTransactionsAsync() - verifies that all event transactions
/// (participants + lancamentos) are retrieved correctly for UI display.
/// </summary>
public class EventTransactionDisplayTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;

    public EventTransactionDisplayTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task GetEventTransactions_IncludesParticipantTransactions()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);

        var evento = new Evento
        {
            NomeEvento = "Test Race",
            TipoEvento = "Race",
            DataEvento = DateTime.UtcNow,
            PrecoSocio = 500
        };
        _dbContext.Eventos.Add(evento);
        await _dbContext.SaveChangesAsync();

        var member = new Person
        {
            NomeCompleto = "João Silva",
            Status = PersonStatus.Socio
        };
        _dbContext.Persons.Add(member);
        await _dbContext.SaveChangesAsync();

        var transaction = new Transaction
        {
            Type = TransactionType.EventIncome,
            IncomeCents = 500,
            EventoId = evento.ID,
            TransactionDate = DateTime.UtcNow
        };
        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync();

        var participant = new EventoPerson
        {
            EventoId = evento.ID,
            PersonId = member.ID,
            TransactionId = transaction.ID,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.Set<EventoPerson>().Add(participant);
        await _dbContext.SaveChangesAsync();

        // Act
        var transactions = await eventoService.GetEventTransactionsAsync(evento.ID);

        // Assert
        Assert.Single(transactions);
        var participantTx = transactions[0];
        Assert.Equal("Participant", participantTx.Type);
        Assert.Contains("João Silva", participantTx.Description);
        Assert.Equal(500, participantTx.IncomeCents);
        Assert.Equal(0, participantTx.ExpenseCents);
    }

    [Fact]
    public async Task GetEventTransactions_IncludesLancamentoIncome()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);

        var evento = new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Race",
            DataEvento = DateTime.UtcNow
        };
        _dbContext.Eventos.Add(evento);
        await _dbContext.SaveChangesAsync();

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Sponsorship",
            Receita = 10000,
            Despesa = 0,
            DataLancamento = DateTime.UtcNow
        };
        _dbContext.Set<EventoLancamento>().Add(lancamento);
        await _dbContext.SaveChangesAsync();

        var transaction = new Transaction
        {
            Type = TransactionType.EventIncome,
            IncomeCents = 10000,
            EventoId = evento.ID,
            EventoLancamentoId = lancamento.ID,
            TransactionDate = lancamento.DataLancamento
        };
        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync();

        // Act
        var transactions = await eventoService.GetEventTransactionsAsync(evento.ID);

        // Assert
        Assert.Single(transactions);
        Assert.Equal("Income", transactions[0].Type);
        Assert.Contains("Sponsorship", transactions[0].Description);
        Assert.Equal(10000, transactions[0].IncomeCents);
    }

    [Fact]
    public async Task GetEventTransactions_IncludesLancamentoExpense()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);

        var evento = new Evento
        {
            NomeEvento = "Test Event",
            TipoEvento = "Race",
            DataEvento = DateTime.UtcNow
        };
        _dbContext.Eventos.Add(evento);
        await _dbContext.SaveChangesAsync();

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "T-shirt printing",
            Receita = 0,
            Despesa = 15000,
            DataLancamento = DateTime.UtcNow
        };
        _dbContext.Set<EventoLancamento>().Add(lancamento);
        await _dbContext.SaveChangesAsync();

        var transaction = new Transaction
        {
            Type = TransactionType.EventExpense,
            ExpenseCents = 15000,
            EventoId = evento.ID,
            EventoLancamentoId = lancamento.ID,
            TransactionDate = lancamento.DataLancamento
        };
        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync();

        // Act
        var transactions = await eventoService.GetEventTransactionsAsync(evento.ID);

        // Assert
        Assert.Single(transactions);
        Assert.Equal("Expense", transactions[0].Type);
        Assert.Contains("T-shirt printing", transactions[0].Description);
        Assert.Equal(15000, transactions[0].ExpenseCents);
    }

    [Fact]
    public async Task GetEventTransactions_CombinesAllTypes()
    {
        // Arrange
        var eventoRepo = new GenericRepository<Evento>(_dbContext);
        var transactionService = new TransactionService(_dbContext);
        var eventoService = new EventoService(eventoRepo, _dbContext, transactionService, null!, NullLogger<EventoService>.Instance);

        var evento = new Evento
        {
            NomeEvento = "Complete Event",
            TipoEvento = "Race",
            DataEvento = DateTime.UtcNow,
            PrecoSocio = 500
        };
        _dbContext.Eventos.Add(evento);
        await _dbContext.SaveChangesAsync();

        // Add participant
        var member = new Person { NomeCompleto = "João Silva", Status = PersonStatus.Socio };
        _dbContext.Persons.Add(member);
        await _dbContext.SaveChangesAsync();

        var participantTx = new Transaction
        {
            Type = TransactionType.EventIncome,
            IncomeCents = 500,
            EventoId = evento.ID,
            TransactionDate = DateTime.UtcNow
        };
        _dbContext.Transactions.Add(participantTx);
        await _dbContext.SaveChangesAsync();

        _dbContext.Set<EventoPerson>().Add(new EventoPerson
        {
            EventoId = evento.ID,
            PersonId = member.ID,
            TransactionId = participantTx.ID
        });
        await _dbContext.SaveChangesAsync();

        // Add income lancamento
        var incomeLanc = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Sponsorship",
            Receita = 5000,
            Despesa = 0,
            DataLancamento = DateTime.UtcNow
        };
        _dbContext.Set<EventoLancamento>().Add(incomeLanc);
        await _dbContext.SaveChangesAsync();

        var incomeTx = new Transaction
        {
            Type = TransactionType.EventIncome,
            IncomeCents = 5000,
            EventoId = evento.ID,
            EventoLancamentoId = incomeLanc.ID,
            TransactionDate = incomeLanc.DataLancamento
        };
        _dbContext.Transactions.Add(incomeTx);
        await _dbContext.SaveChangesAsync();

        // Add expense lancamento
        var expenseLanc = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Venue rental",
            Receita = 0,
            Despesa = 10000,
            DataLancamento = DateTime.UtcNow
        };
        _dbContext.Set<EventoLancamento>().Add(expenseLanc);
        await _dbContext.SaveChangesAsync();

        var expenseTx = new Transaction
        {
            Type = TransactionType.EventExpense,
            ExpenseCents = 10000,
            EventoId = evento.ID,
            EventoLancamentoId = expenseLanc.ID,
            TransactionDate = expenseLanc.DataLancamento
        };
        _dbContext.Transactions.Add(expenseTx);
        await _dbContext.SaveChangesAsync();

        // Act
        var transactions = await eventoService.GetEventTransactionsAsync(evento.ID);

        // Assert
        Assert.Equal(3, transactions.Count);
        Assert.Single(transactions, t => t.Type == "Participant");
        Assert.Single(transactions, t => t.Type == "Income");
        Assert.Single(transactions, t => t.Type == "Expense");
    }
}
