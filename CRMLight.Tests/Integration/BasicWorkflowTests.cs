using CRMLight.Models;
using CRMLight.Repositories;
using CRMLight.Services;
using CRMLight.Tests.TestHelpers;
using CRMLight.ViewModels;

namespace CRMLight.Tests.Integration;

public class BasicWorkflowTests
{
    [Fact]
    public async Task SociosViewModel_CanAddAndLoadSocios()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Socio>(db);
        var service = new SocioService(repo);
        var viewModel = new SociosViewModel(service);

        var newSocio = new Socio 
        { 
            NomeCompleto = "Integration Test Socio",
            Email = "integration@test.com"
        };

        // Test adding
        await viewModel.AddSocioAsync(newSocio);
        Assert.Single(viewModel.Socios);
        Assert.Equal("Integration Test Socio", viewModel.Socios.First().NomeCompleto);

        // Test loading
        await viewModel.LoadSociosAsync();
        Assert.Single(viewModel.Socios);
        Assert.Equal("Integration Test Socio", viewModel.Socios.First().NomeCompleto);
    }

    [Fact]
    public async Task ClientesViewModel_CanAddAndDeleteClientes()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Cliente>(db);
        var service = new ClienteService(repo);
        var viewModel = new ClientesViewModel(service);

        var cliente = new Cliente { NomeCompleto = "Test Cliente" };

        // Add cliente
        await viewModel.AddClienteAsync(cliente);
        Assert.Single(viewModel.Clientes);

        // Delete cliente
        var clienteId = viewModel.Clientes.First().ID;
        await viewModel.DeleteClienteAsync(clienteId);
        Assert.Empty(viewModel.Clientes);
    }

    [Fact]
    public async Task EventoWorkflow_CanCreateEventoAndManageParticipants()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        // Setup services
        var eventoRepo = new GenericRepository<Evento>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);
        
        var eventoService = new EventoService(eventoRepo, db);
        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);
        
        var viewModel = new EventosViewModel(eventoService, socioService, clienteService);

        // Create an evento
        var evento = new Evento 
        { 
            TipoEvento = "Test Event",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,
            PrecoCliente = 1500
        };

        await viewModel.AddEventoAsync(evento);
        Assert.Single(viewModel.Eventos);

        // Add some participants
        var socio = new Socio { NomeCompleto = "Test Socio" };
        var cliente = new Cliente { NomeCompleto = "Test Cliente" };
        
        await socioService.AddSocioAsync(socio);
        await clienteService.AddClienteAsync(cliente);

        // Load participants for the created event
        var eventoId = viewModel.Eventos.First().ID;
        await viewModel.LoadParticipantsAsync(eventoId);
        
        Assert.Single(viewModel.SociosList);
        Assert.Single(viewModel.ClientesList);
        Assert.Equal("Test Socio", viewModel.SociosList.First().NomeCompleto);
        Assert.Equal("Test Cliente", viewModel.ClientesList.First().NomeCompleto);
    }
}