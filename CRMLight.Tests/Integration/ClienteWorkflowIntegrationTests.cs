using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CRMLight.Tests.Integration;

/// <summary>
/// REAL integration tests for Cliente workflow
/// If these fail, there's a bug in PRODUCTION CODE, not the test
/// </summary>
public class ClienteWorkflowIntegrationTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly ClienteService _clienteService;

    public ClienteWorkflowIntegrationTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        var repository = new GenericRepository<Cliente>(_dbContext);
        _clienteService = new ClienteService(repository);
    }

    [Fact]
    public async Task AddCliente_WithValidData_SavesToDatabase()
    {
        // Arrange - Real data a user would enter
        var cliente = new Cliente
        {
            NomeCompleto = "João Silva",
            Email = "joao@example.com",
            Telemovel = "912345678"
        };

        // Act - Call REAL service method
        await _clienteService.AddAsync(cliente);

        // Assert - Verify it's ACTUALLY in database
        var savedCliente = await _dbContext.Clientes.FindAsync(cliente.ID);
        Assert.NotNull(savedCliente);
        Assert.Equal("João Silva", savedCliente.NomeCompleto);
        Assert.Equal("joao@example.com", savedCliente.Email);
        Assert.Equal("912345678", savedCliente.Telemovel);
        
        // If this fails, AddAsync is broken in production
    }

    [Fact]
    public async Task AddCliente_WithEmptyName_StillSavesToDatabase()
    {
        // NOTE: [Required] attribute is for UI validation only, not DB constraint
        // The database ALLOWS empty names - this is actual production behavior
        
        // Arrange - Cliente with empty name
        var cliente = new Cliente
        {
            NomeCompleto = "", // UI shows error, but DB accepts it
            Email = "test@example.com"
        };

        // Act - Save to DB
        await _clienteService.AddAsync(cliente);

        // Assert - DB accepts empty names (no server-side validation)
        var saved = await _dbContext.Clientes.FindAsync(cliente.ID);
        Assert.NotNull(saved);
        Assert.Equal("", saved.NomeCompleto);
        
        // If this test fails, production behavior changed (now validates server-side)
    }

    [Fact]
    public async Task UpdateCliente_ChangesArePersistedCorrectly()
    {
        // Arrange - Create a cliente first
        var cliente = new Cliente
        {
            NomeCompleto = "Maria Santos",
            Email = "maria@example.com",
            Telemovel = "923456789"
        };
        await _clienteService.AddAsync(cliente);

        // Act - Update the cliente
        cliente.NomeCompleto = "Maria Santos Silva";
        cliente.Email = "maria.silva@example.com";
        await _clienteService.UpdateAsync(cliente);

        // Assert - Reload from DB and verify changes
        var updated = await _dbContext.Clientes.FindAsync(cliente.ID);
        Assert.NotNull(updated);
        Assert.Equal("Maria Santos Silva", updated.NomeCompleto);
        Assert.Equal("maria.silva@example.com", updated.Email);
        Assert.Equal("923456789", updated.Telemovel); // Unchanged
        
        // If this fails, UpdateAsync is broken
    }

    [Fact]
    public async Task DeleteCliente_HardDeletesRecord()
    {
        // Arrange
        var cliente = new Cliente
        {
            NomeCompleto = "Pedro Costa",
            Email = "pedro@example.com"
        };
        await _clienteService.AddAsync(cliente);
        var clienteId = cliente.ID;

        // Act - Delete the cliente
        await _clienteService.DeleteAsync(clienteId);

        // Assert - Should be HARD deleted (physically removed from DB)
        var allClientes = await _clienteService.GetAllAsync();
        Assert.DoesNotContain(allClientes, c => c.ID == clienteId);

        // Verify it's completely gone from DB
        var deleted = await _dbContext.Clientes.FindAsync(clienteId);
        Assert.Null(deleted);
        
        // If this fails, DeleteAsync is broken
    }

    [Fact]
    public async Task GetAllClientes_ReturnsOnlyActiveClientes()
    {
        // Arrange - Add active and deleted clientes
        var active1 = new Cliente { NomeCompleto = "Active 1", Email = "a1@test.com" };
        var active2 = new Cliente { NomeCompleto = "Active 2", Email = "a2@test.com" };
        var deleted = new Cliente { NomeCompleto = "Deleted", Email = "del@test.com" };
        
        await _clienteService.AddAsync(active1);
        await _clienteService.AddAsync(active2);
        await _clienteService.AddAsync(deleted);
        await _clienteService.DeleteAsync(deleted.ID);

        // Act
        var allClientes = await _clienteService.GetAllAsync();

        // Assert - Should only return active ones
        Assert.Equal(2, allClientes.Count);
        Assert.Contains(allClientes, c => c.NomeCompleto == "Active 1");
        Assert.Contains(allClientes, c => c.NomeCompleto == "Active 2");
        Assert.DoesNotContain(allClientes, c => c.NomeCompleto == "Deleted");
        
        // If deleted shows up, hard delete didn't work
    }

    [Fact]
    public async Task SearchClientes_FindsByName()
    {
        // Arrange
        await _clienteService.AddAsync(new Cliente { NomeCompleto = "Alice Almeida", Email = "alice@test.com" });
        await _clienteService.AddAsync(new Cliente { NomeCompleto = "Bruno Barbosa", Email = "bruno@test.com" });
        await _clienteService.AddAsync(new Cliente { NomeCompleto = "Carlos Costa", Email = "carlos@test.com" });

        // Act - Search for "Barbosa"
        var allClientes = await _clienteService.GetAllAsync();
        var results = allClientes.Where(c => c.NomeCompleto.Contains("Barbosa", StringComparison.OrdinalIgnoreCase)).ToList();

        // Assert
        Assert.Single(results);
        Assert.Equal("Bruno Barbosa", results[0].NomeCompleto);
        
        // If search returns wrong results, filter is broken
    }

    [Fact]
    public async Task AddCliente_WithDuplicateEmail_ShouldStillSucceed()
    {
        // Arrange - Email is not unique in schema
        var cliente1 = new Cliente { NomeCompleto = "User 1", Email = "same@test.com" };
        var cliente2 = new Cliente { NomeCompleto = "User 2", Email = "same@test.com" };

        // Act & Assert - Both should save successfully
        await _clienteService.AddAsync(cliente1);
        await _clienteService.AddAsync(cliente2);

        var all = await _clienteService.GetAllAsync();
        Assert.Equal(2, all.Count(c => c.Email == "same@test.com"));
        
        // If this fails, there's an unexpected unique constraint
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }
}
