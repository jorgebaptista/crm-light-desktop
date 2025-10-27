using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.ViewModels;

public class EventosViewModelTests
{
    [Fact]
    public async Task LoadEventosAsync_WithNoData_ReturnsEmptyList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        // Act
        await viewModel.LoadEventosAsync();

        // Assert
        Assert.Empty(viewModel.Eventos);
    }

    [Fact]
    public async Task LoadEventosAsync_WithMultipleEventos_ReturnsOrderedByIdDescending()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var evento1 = new Evento { TipoEvento = "First Event", DataEvento = DateTime.Today };
        var evento2 = new Evento { TipoEvento = "Second Event", DataEvento = DateTime.Today };
        var evento3 = new Evento { TipoEvento = "Third Event", DataEvento = DateTime.Today };

        await eventoService.AddEventoAsync(evento1);
        await eventoService.AddEventoAsync(evento2);
        await eventoService.AddEventoAsync(evento3);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        // Act
        await viewModel.LoadEventosAsync();

        // Assert
        Assert.Equal(3, viewModel.Eventos.Count);
        // Should be ordered by ID descending (latest first)
        Assert.True(viewModel.Eventos[0].ID > viewModel.Eventos[1].ID);
        Assert.True(viewModel.Eventos[1].ID > viewModel.Eventos[2].ID);
    }

    [Fact]
    public async Task AddEventoAsync_NewEvento_AddsAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        var evento = new Evento
        {
            TipoEvento = "New Event",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,
            PrecoCliente = 1500
        };

        // Act
        await viewModel.AddEventoAsync(evento);

        // Assert
        Assert.Single(viewModel.Eventos);
        Assert.Equal("New Event", viewModel.Eventos[0].TipoEvento);
    }

    [Fact]
    public async Task UpdateEventoAsync_ExistingEvento_UpdatesAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var evento = new Evento { TipoEvento = "Original Event", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);
        await viewModel.LoadEventosAsync();

        // Act
        evento.TipoEvento = "Updated Event";
        var (updatedEvento, wasUpdated) = await viewModel.UpdateEventoAsync(evento);

        // Assert
        Assert.True(wasUpdated);
        Assert.Equal("Updated Event", updatedEvento.TipoEvento);
        Assert.Single(viewModel.Eventos);
        Assert.Equal("Updated Event", viewModel.Eventos[0].TipoEvento);
    }

    [Fact]
    public async Task DeleteEventoAsync_ExistingEvento_DeletesAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var evento = new Evento { TipoEvento = "To Delete", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);
        await viewModel.LoadEventosAsync();

        Assert.Single(viewModel.Eventos);

        // Act
        await viewModel.DeleteEventoAsync(evento.ID);

        // Assert
        Assert.Empty(viewModel.Eventos);
    }

    [Fact]
    public async Task GetEventoByIdAsync_ExistingEvento_ReturnsEvento()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var evento = new Evento { TipoEvento = "Find Me", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        // Act
        var result = await viewModel.GetEventoByIdAsync(evento.ID);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Find Me", result.TipoEvento);
    }

    [Fact]
    public async Task LoadParticipantsAsync_WithSociosAndClientes_LoadsAllWithCorrectSelection()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var socio1 = new Socio { NomeCompleto = "Member 1" };
        var socio2 = new Socio { NomeCompleto = "Member 2" };
        var cliente1 = new Cliente { NomeCompleto = "Client 1" };

        await socioService.AddSocioAsync(socio1);
        await socioService.AddSocioAsync(socio2);
        await clienteService.AddClienteAsync(cliente1);

        var evento = new Evento { TipoEvento = "Test Event", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);
        await eventoService.AddSocioToEventoAsync(evento.ID, socio1.ID);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        // Act
        await viewModel.LoadParticipantsAsync(evento.ID);

        // Assert
        Assert.Equal(2, viewModel.SociosList.Count);
        Assert.Single(viewModel.ClientesList);
        Assert.True(viewModel.SociosList.First(s => s.ID == socio1.ID).IsSelected);
        Assert.False(viewModel.SociosList.First(s => s.ID == socio2.ID).IsSelected);
        Assert.False(viewModel.ClientesList.First(c => c.ID == cliente1.ID).IsSelected);
    }

    [Fact]
    public async Task SaveParticipantsAsync_RemovesOldAndAddsNewParticipants()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var socio1 = new Socio { NomeCompleto = "Member 1" };
        var socio2 = new Socio { NomeCompleto = "Member 2" };

        await socioService.AddSocioAsync(socio1);
        await socioService.AddSocioAsync(socio2);

        var evento = new Evento { TipoEvento = "Test Event", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);
        await eventoService.AddSocioToEventoAsync(evento.ID, socio1.ID);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);
        await viewModel.LoadParticipantsAsync(evento.ID);

        // Unselect socio1 and select socio2
        viewModel.SociosList.First(s => s.ID == socio1.ID).IsSelected = false;
        viewModel.SociosList.First(s => s.ID == socio2.ID).IsSelected = true;

        // Act
        await viewModel.SaveParticipantsAsync();

        // Assert
        var participants = await eventoService.GetSociosForEventoAsync(evento.ID);
        Assert.Single(participants);
        Assert.Equal(socio2.ID, participants[0].ID);
    }

    [Fact]
    public async Task GetParticipantsRevenueCents_CalculatesCorrectRevenue()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var socio1 = new Socio { NomeCompleto = "Member 1" };
        var socio2 = new Socio { NomeCompleto = "Member 2" };
        var cliente1 = new Cliente { NomeCompleto = "Client 1" };

        await socioService.AddSocioAsync(socio1);
        await socioService.AddSocioAsync(socio2);
        await clienteService.AddClienteAsync(cliente1);

        var evento = new Evento { TipoEvento = "Test Event", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);
        await viewModel.LoadParticipantsAsync(evento.ID);

        // Select 2 socios and 1 cliente
        viewModel.SociosList.First(s => s.ID == socio1.ID).IsSelected = true;
        viewModel.SociosList.First(s => s.ID == socio2.ID).IsSelected = true;
        viewModel.ClientesList.First(c => c.ID == cliente1.ID).IsSelected = true;

        // Act
        var revenue = viewModel.GetParticipantsRevenueCents(evento.ID, 1000, 1500); // €10 socios, €15 clientes

        // Assert
        Assert.Equal(3500, revenue); // (2 * 1000) + (1 * 1500) = 3500 cents = €35
    }

    [Fact]
    public async Task AddLancamentoAsync_AddsLancamentoAndReloads()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var evento = new Evento { TipoEvento = "Test Event", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        // Act
        await viewModel.AddLancamentoAsync(evento.ID, "Income", "Test income", 5000, 0, DateTime.Today);
        await viewModel.AddLancamentoAsync(evento.ID, "Expense", "Test expense", 0, 2000, DateTime.Today);

        // Assert
        var lancamentos = viewModel.GetLancamentosFor(evento.ID);
        Assert.Equal(2, lancamentos.Count);
        Assert.Contains(lancamentos, l => l.Nome == "Income" && l.Receita == 5000);
        Assert.Contains(lancamentos, l => l.Nome == "Expense" && l.Despesa == 2000);
    }

    [Fact]
    public async Task DeleteLancamentoAsync_DeletesLancamentoAndReloads()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var evento = new Evento { TipoEvento = "Test Event", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);
        await viewModel.AddLancamentoAsync(evento.ID, "To Delete", null, 1000, 0, DateTime.Today);

        var lancamentos = viewModel.GetLancamentosFor(evento.ID);
        var lancamentoId = lancamentos[0].ID;

        // Act
        await viewModel.DeleteLancamentoAsync(evento.ID, lancamentoId);

        // Assert
        lancamentos = viewModel.GetLancamentosFor(evento.ID);
        Assert.Empty(lancamentos);
    }

    [Fact]
    public async Task GetLancamentosReceitaCents_SumsAllReceita()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var evento = new Evento { TipoEvento = "Test Event", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);
        await viewModel.AddLancamentoAsync(evento.ID, "Income 1", null, 5000, 0, DateTime.Today);
        await viewModel.AddLancamentoAsync(evento.ID, "Income 2", null, 3000, 0, DateTime.Today);

        // Act
        var total = viewModel.GetLancamentosReceitaCents(evento.ID);

        // Assert
        Assert.Equal(8000, total); // 5000 + 3000
    }

    [Fact]
    public async Task GetLancamentosDespesaCents_SumsAllDespesa()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var evento = new Evento { TipoEvento = "Test Event", DataEvento = DateTime.Today };
        await eventoService.AddEventoAsync(evento);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);
        await viewModel.AddLancamentoAsync(evento.ID, "Expense 1", null, 0, 2000, DateTime.Today);
        await viewModel.AddLancamentoAsync(evento.ID, "Expense 2", null, 0, 1500, DateTime.Today);

        // Act
        var total = viewModel.GetLancamentosDespesaCents(evento.ID);

        // Assert
        Assert.Equal(3500, total); // 2000 + 1500
    }

    [Fact]
    public async Task LoadEventoTiposAsync_LoadsAllEventTypes()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        // EventoTipos are stored in EventoTipo table, not derived from Evento.TipoEvento
        // Need to ensure the EventoTipo records exist
        await eventoService.EnsureEventoTipoExistsAsync("Type A");
        await eventoService.EnsureEventoTipoExistsAsync("Type B");

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        // Act
        await viewModel.LoadEventoTiposAsync();

        // Assert
        Assert.Equal(2, viewModel.EventoTipos.Count);
        Assert.Contains("Type A", viewModel.EventoTipos);
        Assert.Contains("Type B", viewModel.EventoTipos);
    }

    [Fact]
    public async Task PropertyChanged_WhenEventosUpdated_RaisesEvent()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);

        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);

        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        string? changedPropertyName = null;
        viewModel.PropertyChanged += (sender, e) => changedPropertyName = e.PropertyName;

        // Act
        await viewModel.LoadEventosAsync();

        // Assert
        Assert.Equal("Eventos", changedPropertyName);
    }
}
