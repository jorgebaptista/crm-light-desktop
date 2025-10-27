using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Integration;

public class BasicWorkflowTests
{
    [Fact]
    public async Task CanCreateSocioAndRetrieveIt()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Socio>(db);
        var service = new SocioService(repository);

        var socio = new Socio { NomeCompleto = "Integration Test" };
        var created = await service.AddSocioAsync(socio);
        var retrieved = await service.GetSocioByIdAsync(created.ID);

        Assert.NotNull(retrieved);
        Assert.Equal("Integration Test", retrieved!.NomeCompleto);
    }

    [Fact]
    public async Task CanCreateClienteAndDeleteIt()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Cliente>(db);
        var service = new ClienteService(repository);

        var cliente = new Cliente { NomeCompleto = "Delete Test" };
        var created = await service.AddClienteAsync(cliente);
        var deleted = await service.DeleteClienteAsync(created.ID);

        Assert.NotNull(deleted);
        Assert.Equal("Delete Test", deleted!.NomeCompleto);
    }

    [Fact]
    public async Task CanCreateEventoWithParticipants()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        // Setup services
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

        // Create entities
        var socio = await socioService.AddSocioAsync(new Socio { NomeCompleto = "Test Socio" });
        var cliente = await clienteService.AddClienteAsync(new Cliente { NomeCompleto = "Test Cliente" });
        var evento = await eventoService.AddEventoAsync(new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,
            PrecoCliente = 1500
        });

        // Add participants
        await eventoService.AddSocioToEventoAsync(evento.ID, socio.ID);
        await eventoService.AddClienteToEventoAsync(evento.ID, cliente.ID);

        // Verify
        var eventoSocios = await eventoService.GetSociosForEventoAsync(evento.ID);
        var eventoClientes = await eventoService.GetClientesForEventoAsync(evento.ID);

        Assert.Single(eventoSocios);
        Assert.Single(eventoClientes);
        Assert.Equal("Test Socio", eventoSocios.First().NomeCompleto);
        Assert.Equal("Test Cliente", eventoClientes.First().NomeCompleto);
    }
}