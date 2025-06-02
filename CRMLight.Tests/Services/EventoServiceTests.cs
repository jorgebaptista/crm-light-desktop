using CRMLight.Models;
using CRMLight.Repositories;
using CRMLight.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Services;

public class EventoServiceTests
{
    [Fact]
    public async Task UpdateParticipantsAsync_AddsAndRemovesCorrectly()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Evento>(db);
        var service = new EventoService(repo, db);

        var socio1 = new Socio { NomeCompleto = "A" };
        var socio2 = new Socio { NomeCompleto = "B" };
        db.Socios.AddRange(socio1, socio2);

        var cliente1 = new Cliente { NomeCompleto = "C1" };
        var cliente2 = new Cliente { NomeCompleto = "C2" };
        db.Clientes.AddRange(cliente1, cliente2);

        var evento = new Evento { TipoEvento = "Passeio", DataEvento = DateTime.Today, PrecoSocio = 1000, PrecoCliente = 1500 };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        db.EventoSocios.Add(new EventoSocio { EventoId = evento.ID, SocioId = socio1.ID });
        await db.SaveChangesAsync();

        var sociosVM = new List<CRMLight.ViewModels.SocioParticipantViewModel>
        {
            new() { SocioId = socio1.ID, NomeCompleto = socio1.NomeCompleto, IsSelected = false },
            new() { SocioId = socio2.ID, NomeCompleto = socio2.NomeCompleto, IsSelected = true }
        };
        var clientesVM = new List<CRMLight.ViewModels.ClienteParticipantViewModel>
        {
            new() { ClienteId = cliente1.ID, NomeCompleto = cliente1.NomeCompleto, IsSelected = true },
            new() { ClienteId = cliente2.ID, NomeCompleto = cliente2.NomeCompleto, IsSelected = false }
        };

        await service.UpdateParticipantsAsync(evento.ID, sociosVM, clientesVM);

        var updated = await db.Eventos
            .Include(e => e.EventoSocios)
            .Include(e => e.EventoClientes)
            .FirstAsync(e => e.ID == evento.ID);

        Assert.DoesNotContain(updated.EventoSocios, es => es.SocioId == socio1.ID);
        Assert.Contains(updated.EventoSocios, es => es.SocioId == socio2.ID);
        Assert.Contains(updated.EventoClientes, ec => ec.ClienteId == cliente1.ID);
        Assert.DoesNotContain(updated.EventoClientes, ec => ec.ClienteId == cliente2.ID);
    }

    [Fact]
    public async Task GetEventoWithParticipantsAsync_ReturnsIncludes()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Evento>(db);
        var service = new EventoService(repo, db);

        var socio = new Socio { NomeCompleto = "A" };
        var cliente = new Cliente { NomeCompleto = "C" };
        db.Socios.Add(socio);
        db.Clientes.Add(cliente);
        var evento = new Evento { TipoEvento = "Teste", DataEvento = DateTime.Today, PrecoSocio = 1000, PrecoCliente = 2000 };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        db.EventoSocios.Add(new EventoSocio { EventoId = evento.ID, SocioId = socio.ID });
        db.EventoClientes.Add(new EventoCliente { EventoId = evento.ID, ClienteId = cliente.ID });
        await db.SaveChangesAsync();

        var loaded = await service.GetEventoWithParticipantsAsync(evento.ID);

        Assert.NotNull(loaded);
        Assert.Single(loaded!.EventoSocios);
        Assert.Single(loaded.EventoClientes);
    }
}

