using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests for EventoService Transaction creation.
/// Validates that event participant registration creates correct Transactions for Balance calculations.
/// </summary>
public class EventoServiceTransactionTests
{
    private static EventoService CreateService(AppDbContext db)
    {
        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var transactionService = new TransactionService(db);
        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        return new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, transactionService, receiptService);
    }

    #region Event Participant Registration - Socio

    [Fact]
    public async Task AddSocioParticipant_CreatesTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500, // €15.00
            PrecoCliente = 2000 // €20.00
        });

        var socio = new Socio { NomeCompleto = "João Silva", Email = "joao@test.com" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        // Act
        await service.AddSocioParticipantAsync(evento.ID, socio.ID);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        var transaction = transactions.Single();

        Assert.NotNull(transaction);
        Assert.Equal(TransactionType.EventIncome, transaction.Type);
    }

    [Fact]
    public async Task AddSocioParticipant_TransactionAmountMatchesEventPrice()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var socio = new Socio { NomeCompleto = "João Silva", Email = "joao@test.com" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        // Act
        await service.AddSocioParticipantAsync(evento.ID, socio.ID);

        // Assert
        var transaction = await db.Transactions.SingleAsync();
        Assert.Equal(evento.PrecoSocio, transaction.IncomeCents);
        Assert.Equal(0, transaction.ExpenseCents);
    }

    [Fact]
    public async Task AddSocioParticipant_TransactionLinksToEvent()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var socio = new Socio { NomeCompleto = "João Silva", Email = "joao@test.com" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        // Act
        await service.AddSocioParticipantAsync(evento.ID, socio.ID);

        // Assert
        var transaction = await db.Transactions.SingleAsync();
        Assert.Equal(evento.ID, transaction.EventoId);
    }

    [Fact]
    public async Task AddSocioParticipant_EventoSocioLinksToTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var socio = new Socio { NomeCompleto = "João Silva", Email = "joao@test.com" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        // Act
        await service.AddSocioParticipantAsync(evento.ID, socio.ID);

        // Assert
        var eventoSocio = await db.Set<EventoSocio>().SingleAsync();
        var transaction = await db.Transactions.SingleAsync();

        Assert.NotNull(eventoSocio.TransactionId);
        Assert.Equal(transaction.ID, eventoSocio.TransactionId);
    }

    #endregion

    #region Event Participant Registration - Cliente

    [Fact]
    public async Task AddClienteParticipant_CreatesTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var cliente = new Cliente { NomeCompleto = "Maria Santos", Email = "maria@test.com" };
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();

        // Act
        await service.AddClienteParticipantAsync(evento.ID, cliente.ID);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        var transaction = transactions.Single();

        Assert.NotNull(transaction);
        Assert.Equal(TransactionType.EventIncome, transaction.Type);
    }

    [Fact]
    public async Task AddClienteParticipant_TransactionAmountMatchesEventPrice()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var cliente = new Cliente { NomeCompleto = "Maria Santos", Email = "maria@test.com" };
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();

        // Act
        await service.AddClienteParticipantAsync(evento.ID, cliente.ID);

        // Assert
        var transaction = await db.Transactions.SingleAsync();
        Assert.Equal(evento.PrecoCliente, transaction.IncomeCents);
        Assert.Equal(0, transaction.ExpenseCents);
    }

    [Fact]
    public async Task AddClienteParticipant_TransactionLinksToEvent()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var cliente = new Cliente { NomeCompleto = "Maria Santos", Email = "maria@test.com" };
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();

        // Act
        await service.AddClienteParticipantAsync(evento.ID, cliente.ID);

        // Assert
        var transaction = await db.Transactions.SingleAsync();
        Assert.Equal(evento.ID, transaction.EventoId);
    }

    [Fact]
    public async Task AddClienteParticipant_EventoClienteLinksToTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var cliente = new Cliente { NomeCompleto = "Maria Santos", Email = "maria@test.com" };
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();

        // Act
        await service.AddClienteParticipantAsync(evento.ID, cliente.ID);

        // Assert
        var eventoCliente = await db.Set<EventoCliente>().SingleAsync();
        var transaction = await db.Transactions.SingleAsync();

        Assert.NotNull(eventoCliente.TransactionId);
        Assert.Equal(transaction.ID, eventoCliente.TransactionId);
    }

    #endregion

    #region Multiple Participants

    [Fact]
    public async Task AddMultipleParticipants_CreatesIndependentTransactions()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var socio1 = new Socio { NomeCompleto = "João Silva", Email = "joao@test.com" };
        var socio2 = new Socio { NomeCompleto = "Pedro Costa", Email = "pedro@test.com" };
        db.Socios.Add(socio1);
        db.Socios.Add(socio2);
        await db.SaveChangesAsync();

        // Act
        await service.AddSocioParticipantAsync(evento.ID, socio1.ID);
        await service.AddSocioParticipantAsync(evento.ID, socio2.ID);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Equal(2, transactions.Count);

        foreach (var transaction in transactions)
        {
            Assert.Equal(TransactionType.EventIncome, transaction.Type);
            Assert.Equal(evento.PrecoSocio, transaction.IncomeCents);
            Assert.Equal(evento.ID, transaction.EventoId);
        }
    }

    [Fact]
    public async Task AddSamePersonTwice_ThrowsException()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var socio = new Socio { NomeCompleto = "João Silva", Email = "joao@test.com" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        // Act
        await service.AddSocioParticipantAsync(evento.ID, socio.ID);

        // Assert - Should throw when trying to add same person again
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await service.AddSocioParticipantAsync(evento.ID, socio.ID);
        });

        // Verify only ONE transaction was created
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
    }

    #endregion

    #region Event Lancamentos - Income Only

    [Fact]
    public async Task AddLancamento_IncomeOnly_CreatesOneTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Sponsorship",
            Receita = 5000, // €50.00 income
            Despesa = 0,
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
    }

    [Fact]
    public async Task AddLancamento_IncomeOnly_CorrectAmount()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Sponsorship",
            Receita = 5000,
            Despesa = 0,
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transaction = await db.Transactions.SingleAsync();
        Assert.Equal(TransactionType.EventIncome, transaction.Type);
        Assert.Equal(5000, transaction.IncomeCents);
        Assert.Equal(0, transaction.ExpenseCents);
    }

    #endregion

    #region Event Lancamentos - Expense Only

    [Fact]
    public async Task AddLancamento_ExpenseOnly_CreatesOneTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Venue rental",
            Receita = 0,
            Despesa = 8000, // €80.00 expense
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
    }

    [Fact]
    public async Task AddLancamento_ExpenseOnly_CorrectAmount()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Venue rental",
            Receita = 0,
            Despesa = 8000,
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transaction = await db.Transactions.SingleAsync();
        Assert.Equal(TransactionType.EventExpense, transaction.Type);
        Assert.Equal(0, transaction.IncomeCents);
        Assert.Equal(8000, transaction.ExpenseCents);
    }

    #endregion

    #region Event Lancamentos - Both Income and Expense

    [Fact]
    public async Task AddLancamento_BothIncomeAndExpense_CreatesTwoTransactions()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Bar sales and supplies",
            Receita = 3000, // €30.00 income
            Despesa = 1200, // €12.00 expense
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Equal(2, transactions.Count);
    }

    [Fact]
    public async Task AddLancamento_BothIncomeAndExpense_CorrectAmounts()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Bar sales and supplies",
            Receita = 3000,
            Despesa = 1200,
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Equal(2, transactions.Count);

        var incomeTransaction = transactions.Single(t => t.Type == TransactionType.EventIncome);
        Assert.Equal(3000, incomeTransaction.IncomeCents);
        Assert.Equal(0, incomeTransaction.ExpenseCents);

        var expenseTransaction = transactions.Single(t => t.Type == TransactionType.EventExpense);
        Assert.Equal(0, expenseTransaction.IncomeCents);
        Assert.Equal(1200, expenseTransaction.ExpenseCents);
    }

    #endregion

    #region Event Lancamentos - Linking

    [Fact]
    public async Task AddLancamento_TransactionsLinkToLancamento()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Test lancamento",
            Receita = 3000,
            Despesa = 1200,
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.All(transactions, t => Assert.Equal(lancamento.ID, t.EventoLancamentoId));
    }

    [Fact]
    public async Task AddLancamento_TransactionsLinkToEvent()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Test lancamento",
            Receita = 3000,
            Despesa = 1200,
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.All(transactions, t => Assert.Equal(evento.ID, t.EventoId));
    }

    #endregion

    #region Event Lancamentos - Edge Cases

    [Fact]
    public async Task AddLancamento_ZeroAmount_NoTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Zero amount lancamento",
            Receita = 0,
            Despesa = 0,
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Empty(transactions); // No transaction for zero amounts
    }

    [Fact]
    public async Task AddLancamento_MultipleForSameEvent_IndependentTransactions()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.UtcNow.AddDays(7),
            PrecoSocio = 1500,
            PrecoCliente = 2000
        });

        var lancamento1 = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "First lancamento",
            Receita = 1000,
            Despesa = 0,
            DataLancamento = DateTime.UtcNow
        };

        var lancamento2 = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Second lancamento",
            Receita = 0,
            Despesa = 500,
            DataLancamento = DateTime.UtcNow
        };

        // Act
        await service.AddLancamentoAsync(lancamento1);
        await service.AddLancamentoAsync(lancamento2);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Equal(2, transactions.Count);

        var t1 = transactions.Single(t => t.EventoLancamentoId == lancamento1.ID);
        Assert.Equal(TransactionType.EventIncome, t1.Type);
        Assert.Equal(1000, t1.IncomeCents);

        var t2 = transactions.Single(t => t.EventoLancamentoId == lancamento2.ID);
        Assert.Equal(TransactionType.EventExpense, t2.Type);
        Assert.Equal(500, t2.ExpenseCents);
    }

    #endregion
}
