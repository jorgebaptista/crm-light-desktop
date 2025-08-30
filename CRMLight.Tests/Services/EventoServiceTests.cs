using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class EventoServiceTests
{
    [Fact]
    public async Task AddEventoAsync_SavesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var service = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db);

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
    public async Task ManageParticipants_AddsAndRemovesCorrectly()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var service = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db);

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
}