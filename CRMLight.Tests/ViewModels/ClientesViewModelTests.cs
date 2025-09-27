using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.ViewModels;

public class ClientesViewModelTests
{
    [Fact]
    public async Task LoadClientesAsync_WithNoData_ReturnsEmptyList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var viewModel = new ClientesViewModel(clienteService, socioService);

        // Act
        await viewModel.LoadClientesAsync();

        // Assert
        Assert.Empty(viewModel.Clientes);
    }

    [Fact]
    public async Task LoadClientesAsync_WithMultipleClientes_ReturnsAllClientes()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var cliente1 = new Cliente { NomeCompleto = "Client One", Email = "client1@example.com" };
        var cliente2 = new Cliente { NomeCompleto = "Client Two", Email = "client2@example.com" };

        await clienteService.AddClienteAsync(cliente1);
        await clienteService.AddClienteAsync(cliente2);

        var viewModel = new ClientesViewModel(clienteService, socioService);

        // Act
        await viewModel.LoadClientesAsync();

        // Assert
        Assert.Equal(2, viewModel.Clientes.Count);
        Assert.Contains(viewModel.Clientes, c => c.NomeCompleto == "Client One");
        Assert.Contains(viewModel.Clientes, c => c.NomeCompleto == "Client Two");
    }

    [Fact]
    public async Task AddClienteAsync_NewCliente_AddsAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var viewModel = new ClientesViewModel(clienteService, socioService);
        var cliente = new Cliente { NomeCompleto = "New Client", Email = "new@example.com" };

        // Act
        await viewModel.AddClienteAsync(cliente);

        // Assert
        Assert.Single(viewModel.Clientes);
        Assert.Equal("New Client", viewModel.Clientes[0].NomeCompleto);
    }

    [Fact]
    public async Task UpdateClienteAsync_ExistingCliente_UpdatesAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var cliente = new Cliente { NomeCompleto = "Original Name", Email = "test@example.com" };
        await clienteService.AddClienteAsync(cliente);

        var viewModel = new ClientesViewModel(clienteService, socioService);
        await viewModel.LoadClientesAsync();

        // Act
        cliente.NomeCompleto = "Updated Name";
        var (updatedCliente, wasUpdated) = await viewModel.UpdateClienteAsync(cliente);

        // Assert
        Assert.True(wasUpdated);
        Assert.Equal("Updated Name", updatedCliente.NomeCompleto);
        Assert.Single(viewModel.Clientes);
        Assert.Equal("Updated Name", viewModel.Clientes[0].NomeCompleto);
    }

    [Fact]
    public async Task DeleteClienteAsync_ExistingCliente_DeletesAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var cliente = new Cliente { NomeCompleto = "To Delete", Email = "delete@example.com" };
        await clienteService.AddClienteAsync(cliente);

        var viewModel = new ClientesViewModel(clienteService, socioService);
        await viewModel.LoadClientesAsync();

        Assert.Single(viewModel.Clientes);

        // Act
        await viewModel.DeleteClienteAsync(cliente.ID);

        // Assert
        Assert.Empty(viewModel.Clientes);
    }

    [Fact]
    public async Task ConvertClienteToSocioAsync_ExistingCliente_CreatessSocioAndDeletesCliente()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var cliente = new Cliente { NomeCompleto = "Convert Me", Email = "convert@example.com" };
        await clienteService.AddClienteAsync(cliente);

        var viewModel = new ClientesViewModel(clienteService, socioService);
        await viewModel.LoadClientesAsync();

        var socio = new Socio
        {
            NomeCompleto = cliente.NomeCompleto,
            Email = cliente.Email,
            DataVencimentoQuotas = DateTime.Now.AddMonths(6),
            ValorQuotas = 2500
        };

        // Act
        await viewModel.ConvertClienteToSocioAsync(cliente, socio);

        // Assert
        Assert.Empty(viewModel.Clientes);
        var socios = await socioService.GetAllSociosAsync();
        Assert.Single(socios);
        Assert.Equal("Convert Me", socios[0].NomeCompleto);
    }

    [Fact]
    public async Task GetClienteByIdAsync_ExistingCliente_ReturnsCliente()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var cliente = new Cliente { NomeCompleto = "Find Me", Email = "findme@example.com" };
        await clienteService.AddClienteAsync(cliente);

        var viewModel = new ClientesViewModel(clienteService, socioService);

        // Act
        var result = await viewModel.GetClienteByIdAsync(cliente.ID);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Find Me", result.NomeCompleto);
        Assert.Equal("findme@example.com", result.Email);
    }

    [Fact]
    public async Task GetClienteByIdAsync_NonExistingId_ReturnsNull()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var viewModel = new ClientesViewModel(clienteService, socioService);

        // Act
        var result = await viewModel.GetClienteByIdAsync(9999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task PropertyChanged_WhenClientesUpdated_RaisesEvent()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var clienteRepo = new GenericRepository<Cliente>(db);
        var socioRepo = new GenericRepository<Socio>(db);
        var clienteService = new ClienteService(clienteRepo);
        var socioService = new SocioService(socioRepo);

        var viewModel = new ClientesViewModel(clienteService, socioService);
        string? changedPropertyName = null;
        viewModel.PropertyChanged += (sender, e) => changedPropertyName = e.PropertyName;

        // Act
        await viewModel.LoadClientesAsync();

        // Assert
        Assert.Equal("Clientes", changedPropertyName);
    }
}
