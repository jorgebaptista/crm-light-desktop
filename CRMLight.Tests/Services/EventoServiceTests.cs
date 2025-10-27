using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class EventoServiceTests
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

    #region Basic CRUD Tests

    [Fact]
    public async Task GetAllEventosAsync_WithNoData_ReturnsEmptyList()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var result = await service.GetAllEventosAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAllEventosAsync_WithMultipleEvents_ReturnsAll()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        await service.AddEventoAsync(new Evento { TipoEvento = "Event 1", DataEvento = DateTime.Today });
        await service.AddEventoAsync(new Evento { TipoEvento = "Event 2", DataEvento = DateTime.Today.AddDays(1) });
        await service.AddEventoAsync(new Evento { TipoEvento = "Event 3", DataEvento = DateTime.Today.AddDays(2) });

        var result = await service.GetAllEventosAsync();

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task AddEventoAsync_SavesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,
            PrecoCliente = 1500
        };

        var result = await service.AddEventoAsync(evento);

        Assert.NotEqual(0, result.ID);
        Assert.Equal("Test Event", result.TipoEvento);
    }

    [Fact]
    public async Task GetEventoByIdAsync_ExistingEvent_ReturnsEvent()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });

        var result = await service.GetEventoByIdAsync(evento.ID);

        Assert.NotNull(result);
        Assert.Equal(evento.ID, result.ID);
        Assert.Equal("Test", result.TipoEvento);
    }

    [Fact]
    public async Task GetEventoByIdAsync_NonExistingEvent_ReturnsNull()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var result = await service.GetEventoByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateEventoAsync_ExistingEvent_UpdatesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Original", DataEvento = DateTime.Today });

        var allEventos = await service.GetAllEventosAsync();
        var eventoToUpdate = allEventos.First();
        eventoToUpdate.TipoEvento = "Updated";
        eventoToUpdate.PrecoSocio = 2000;

        var (updated, wasUpdated) = await service.UpdateEventoAsync(eventoToUpdate);

        Assert.True(wasUpdated);
        Assert.Equal("Updated", updated.TipoEvento);
        Assert.Equal(2000, updated.PrecoSocio);
    }

    [Fact]
    public async Task UpdateEventoAsync_NoChanges_ReturnsFalse()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today, PrecoSocio = 1000 });

        var allEventos = await service.GetAllEventosAsync();
        var eventoToUpdate = allEventos.First();

        var (updated, wasUpdated) = await service.UpdateEventoAsync(eventoToUpdate);

        Assert.False(wasUpdated);
        Assert.Equal("Test", updated.TipoEvento);
    }

    [Fact]
    public async Task DeleteEventoAsync_ExistingEvent_DeletesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "To Delete", DataEvento = DateTime.Today });

        var deleted = await service.DeleteEventoAsync(evento.ID);
        var result = await service.GetEventoByIdAsync(evento.ID);

        Assert.NotNull(deleted);
        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteEventoAsync_NonExistingEvent_ReturnsNull()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var deleted = await service.DeleteEventoAsync(999);

        Assert.Null(deleted);
    }

    #endregion Basic CRUD Tests

    #region Participant Management Tests

    [Fact]
    public async Task GetSociosForEventoAsync_WithNoParticipants_ReturnsEmptyList()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });

        var result = await service.GetSociosForEventoAsync(evento.ID);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetClientesForEventoAsync_WithNoParticipants_ReturnsEmptyList()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });

        var result = await service.GetClientesForEventoAsync(evento.ID);

        Assert.Empty(result);
    }

    [Fact]
    public async Task AddSocioToEventoAsync_NewParticipant_AddsSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var socio = new Socio { NomeCompleto = "Test Socio" };
        db.Socios.Add(socio);
        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        await service.AddSocioToEventoAsync(evento.ID, socio.ID);
        var result = await service.GetSociosForEventoAsync(evento.ID);

        Assert.Single(result);
        Assert.Equal("Test Socio", result[0].NomeCompleto);
    }

    [Fact]
    public async Task AddSocioToEventoAsync_DuplicateParticipant_DoesNotDuplicate()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var socio = new Socio { NomeCompleto = "Test Socio" };
        db.Socios.Add(socio);
        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        await service.AddSocioToEventoAsync(evento.ID, socio.ID);
        await service.AddSocioToEventoAsync(evento.ID, socio.ID); // Add again
        var result = await service.GetSociosForEventoAsync(evento.ID);

        Assert.Single(result); // Should only have one
    }

    [Fact]
    public async Task AddClienteToEventoAsync_NewParticipant_AddsSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var cliente = new Cliente { NomeCompleto = "Test Cliente" };
        db.Clientes.Add(cliente);
        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        await service.AddClienteToEventoAsync(evento.ID, cliente.ID);
        var result = await service.GetClientesForEventoAsync(evento.ID);

        Assert.Single(result);
        Assert.Equal("Test Cliente", result[0].NomeCompleto);
    }

    [Fact]
    public async Task AddClienteToEventoAsync_DuplicateParticipant_DoesNotDuplicate()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var cliente = new Cliente { NomeCompleto = "Test Cliente" };
        db.Clientes.Add(cliente);
        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        await service.AddClienteToEventoAsync(evento.ID, cliente.ID);
        await service.AddClienteToEventoAsync(evento.ID, cliente.ID); // Add again
        var result = await service.GetClientesForEventoAsync(evento.ID);

        Assert.Single(result); // Should only have one
    }

    [Fact]
    public async Task RemoveSocioFromEventoAsync_ExistingParticipant_RemovesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var socio = new Socio { NomeCompleto = "Test Socio" };
        db.Socios.Add(socio);
        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        await service.AddSocioToEventoAsync(evento.ID, socio.ID);
        await service.RemoveSocioFromEventoAsync(evento.ID, socio.ID);
        var result = await service.GetSociosForEventoAsync(evento.ID);

        Assert.Empty(result);
    }

    [Fact]
    public async Task RemoveSocioFromEventoAsync_NonExistingParticipant_DoesNothing()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        // Should not throw
        await service.RemoveSocioFromEventoAsync(evento.ID, 999);
        var result = await service.GetSociosForEventoAsync(evento.ID);

        Assert.Empty(result);
    }

    [Fact]
    public async Task RemoveClienteFromEventoAsync_ExistingParticipant_RemovesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var cliente = new Cliente { NomeCompleto = "Test Cliente" };
        db.Clientes.Add(cliente);
        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        await service.AddClienteToEventoAsync(evento.ID, cliente.ID);
        await service.RemoveClienteFromEventoAsync(evento.ID, cliente.ID);
        var result = await service.GetClientesForEventoAsync(evento.ID);

        Assert.Empty(result);
    }

    [Fact]
    public async Task RemoveClienteFromEventoAsync_NonExistingParticipant_DoesNothing()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        // Should not throw
        await service.RemoveClienteFromEventoAsync(evento.ID, 999);
        var result = await service.GetClientesForEventoAsync(evento.ID);

        Assert.Empty(result);
    }

    [Fact]
    public async Task ManageParticipants_AddsAndRemovesCorrectly()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        // Create test data
        var socio = new Socio { NomeCompleto = "Test Socio" };
        var cliente = new Cliente { NomeCompleto = "Test Cliente" };
        db.Socios.Add(socio);
        db.Clientes.Add(cliente);

        var evento = new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,
            PrecoCliente = 1500
        };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        // Add participants
        await service.AddSocioToEventoAsync(evento.ID, socio.ID);
        await service.AddClienteToEventoAsync(evento.ID, cliente.ID);

        // Verify they were added
        var eventoSocios = await service.GetSociosForEventoAsync(evento.ID);
        var eventoClientes = await service.GetClientesForEventoAsync(evento.ID);

        Assert.Single(eventoSocios);
        Assert.Single(eventoClientes);
        Assert.Equal("Test Socio", eventoSocios.First().NomeCompleto);
        Assert.Equal("Test Cliente", eventoClientes.First().NomeCompleto);

        // Remove participants
        await service.RemoveSocioFromEventoAsync(evento.ID, socio.ID);
        await service.RemoveClienteFromEventoAsync(evento.ID, cliente.ID);

        // Verify they were removed
        var emptyEventoSocios = await service.GetSociosForEventoAsync(evento.ID);
        var emptyEventoClientes = await service.GetClientesForEventoAsync(evento.ID);

        Assert.Empty(emptyEventoSocios);
        Assert.Empty(emptyEventoClientes);
    }

    [Fact]
    public async Task ManageParticipants_MultipleParticipants_WorksCorrectly()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var socio1 = new Socio { NomeCompleto = "Socio 1" };
        var socio2 = new Socio { NomeCompleto = "Socio 2" };
        var socio3 = new Socio { NomeCompleto = "Socio 3" };
        db.Socios.AddRange(socio1, socio2, socio3);

        var evento = new Evento { TipoEvento = "Test", DataEvento = DateTime.Today };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        await service.AddSocioToEventoAsync(evento.ID, socio1.ID);
        await service.AddSocioToEventoAsync(evento.ID, socio2.ID);
        await service.AddSocioToEventoAsync(evento.ID, socio3.ID);

        var result = await service.GetSociosForEventoAsync(evento.ID);

        Assert.Equal(3, result.Count);
        Assert.Contains(result, s => s.NomeCompleto == "Socio 1");
        Assert.Contains(result, s => s.NomeCompleto == "Socio 2");
        Assert.Contains(result, s => s.NomeCompleto == "Socio 3");
    }

    #endregion Participant Management Tests

    #region EventoTipo Tests

    [Fact]
    public async Task GetAllEventoTiposAsync_WithNoData_ReturnsEmptyList()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var result = await service.GetAllEventoTiposAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAllEventoTiposAsync_WithData_ReturnsOrderedList()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        await service.EnsureEventoTipoExistsAsync("Zebra");
        await service.EnsureEventoTipoExistsAsync("Apple");
        await service.EnsureEventoTipoExistsAsync("Banana");

        var result = await service.GetAllEventoTiposAsync();

        Assert.Equal(3, result.Count);
        Assert.Equal("Apple", result[0]);
        Assert.Equal("Banana", result[1]);
        Assert.Equal("Zebra", result[2]);
    }

    [Fact]
    public async Task EnsureEventoTipoExistsAsync_NewTipo_CreatesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        await service.EnsureEventoTipoExistsAsync("Treino");
        var result = await service.GetAllEventoTiposAsync();

        Assert.Single(result);
        Assert.Equal("Treino", result[0]);
    }

    [Fact]
    public async Task EnsureEventoTipoExistsAsync_ExistingTipo_DoesNotDuplicate()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        await service.EnsureEventoTipoExistsAsync("Treino");
        await service.EnsureEventoTipoExistsAsync("Treino"); // Add again
        await service.EnsureEventoTipoExistsAsync("treino"); // Different case
        var result = await service.GetAllEventoTiposAsync();

        Assert.Single(result); // Should only have one
    }

    [Fact]
    public async Task EnsureEventoTipoExistsAsync_NullOrWhitespace_DoesNothing()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        await service.EnsureEventoTipoExistsAsync(null);
        await service.EnsureEventoTipoExistsAsync("");
        await service.EnsureEventoTipoExistsAsync("   ");
        var result = await service.GetAllEventoTiposAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task EnsureEventoTipoExistsAsync_TrimsWhitespace()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        await service.EnsureEventoTipoExistsAsync("  Treino  ");
        var result = await service.GetAllEventoTiposAsync();

        Assert.Single(result);
        Assert.Equal("Treino", result[0]); // Should be trimmed
    }

    #endregion EventoTipo Tests

    #region Lancamento Tests

    [Fact]
    public async Task GetLancamentosAsync_WithNoData_ReturnsEmptyList()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });

        var result = await service.GetLancamentosAsync(evento.ID);

        Assert.Empty(result);
    }

    [Fact]
    public async Task AddLancamentoAsync_SavesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Test Lancamento",
            Receita = 5000,
            Despesa = 0,
            DataLancamento = DateTime.Today
        };

        var result = await service.AddLancamentoAsync(lancamento);

        Assert.NotEqual(0, result.ID);
        Assert.Equal("Test Lancamento", result.Nome);
    }

    [Fact]
    public async Task GetLancamentosAsync_OrdersByDateAndId()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });

        await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Third",
            Receita = 1000,
            DataLancamento = DateTime.Today.AddDays(2)
        });

        await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "First",
            Receita = 1000,
            DataLancamento = DateTime.Today
        });

        await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Second",
            Receita = 1000,
            DataLancamento = DateTime.Today.AddDays(1)
        });

        var result = await service.GetLancamentosAsync(evento.ID);

        Assert.Equal(3, result.Count);
        Assert.Equal("First", result[0].Nome);
        Assert.Equal("Second", result[1].Nome);
        Assert.Equal("Third", result[2].Nome);
    }

    [Fact]
    public async Task UpdateLancamentoAsync_ExistingLancamento_UpdatesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });
        await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Original",
            Receita = 1000,
            DataLancamento = DateTime.Today
        });

        // Get fresh reference to avoid tracking issues
        var lancamentos = await service.GetLancamentosAsync(evento.ID);
        var lancamento = lancamentos[0];

        lancamento.Nome = "Updated";
        lancamento.Receita = 2000;

        var (updated, wasUpdated) = await service.UpdateLancamentoAsync(lancamento);

        Assert.True(wasUpdated);
        Assert.Equal("Updated", updated.Nome);
        Assert.Equal(2000, updated.Receita);
    }

    [Fact]
    public async Task UpdateLancamentoAsync_NoChanges_ReturnsFalse()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });
        var lancamento = await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Test",
            Receita = 1000,
            DataLancamento = DateTime.Today
        });

        var (updated, wasUpdated) = await service.UpdateLancamentoAsync(lancamento);

        Assert.False(wasUpdated);
        Assert.Equal("Test", updated.Nome);
    }

    [Fact]
    public async Task UpdateLancamentoAsync_NonExistingLancamento_CreatesNew()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });
        var lancamento = new EventoLancamento
        {
            ID = 999,
            EventoId = evento.ID,
            Nome = "New",
            Receita = 1000
        };

        var (updated, wasUpdated) = await service.UpdateLancamentoAsync(lancamento);

        Assert.True(wasUpdated);
        // Note: Service doesn't reset ID, so it keeps the provided ID
        Assert.Equal(999, updated.ID);
        Assert.Equal("New", updated.Nome);
    }

    [Fact]
    public async Task DeleteLancamentoAsync_ExistingLancamento_DeletesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test", DataEvento = DateTime.Today });
        var lancamento = await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "To Delete",
            Receita = 1000
        });

        await service.DeleteLancamentoAsync(lancamento.ID);
        var result = await service.GetLancamentosAsync(evento.ID);

        Assert.Empty(result);
    }

    [Fact]
    public async Task DeleteLancamentoAsync_NonExistingLancamento_DoesNothing()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        // Should not throw
        await service.DeleteLancamentoAsync(999);
    }

    [Fact]
    public async Task Lancamentos_CompleteWorkflow_WorksCorrectly()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = await service.AddEventoAsync(new Evento { TipoEvento = "Test Event", DataEvento = DateTime.Today });

        // Add multiple lancamentos
        var receita1 = await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Inscrições",
            Receita = 50000,
            Despesa = 0
        });

        var receita2 = await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Patrocínio",
            Receita = 30000,
            Despesa = 0
        });

        var despesa1 = await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Medalhas",
            Receita = 0,
            Despesa = 20000
        });

        var despesa2 = await service.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Autocarro",
            Receita = 0,
            Despesa = 15000
        });

        // Get all lancamentos
        var lancamentos = await service.GetLancamentosAsync(evento.ID);

        Assert.Equal(4, lancamentos.Count);

        // Calculate balance
        var totalReceita = lancamentos.Sum(l => l.Receita);
        var totalDespesa = lancamentos.Sum(l => l.Despesa);
        var saldo = totalReceita - totalDespesa;

        Assert.Equal(80000, totalReceita); // 50000 + 30000
        Assert.Equal(35000, totalDespesa); // 20000 + 15000
        Assert.Equal(45000, saldo);

        // Update one lancamento
        receita1.Receita = 55000;
        await service.UpdateLancamentoAsync(receita1);

        // Delete one lancamento
        await service.DeleteLancamentoAsync(despesa2.ID);

        // Verify final state
        var finalLancamentos = await service.GetLancamentosAsync(evento.ID);
        Assert.Equal(3, finalLancamentos.Count);

        var finalReceita = finalLancamentos.Sum(l => l.Receita);
        var finalDespesa = finalLancamentos.Sum(l => l.Despesa);

        Assert.Equal(85000, finalReceita); // 55000 + 30000
        Assert.Equal(20000, finalDespesa); // Only medalhas
    }

    #endregion Lancamento Tests
}