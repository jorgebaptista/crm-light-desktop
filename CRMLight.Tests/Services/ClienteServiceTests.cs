using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class ClienteServiceTests
{
    [Fact]
    public async Task AddClienteAsync_SavesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Cliente>(db);
        var service = new ClienteService(repo);

        var cliente = new Cliente
        {
            NomeCompleto = "Test Cliente",
            Email = "cliente@test.com"
        };

        await service.AddClienteAsync(cliente);

        // Verify it was saved with an ID
        Assert.NotEqual(0, cliente.ID);
        Assert.Equal("Test Cliente", cliente.NomeCompleto);

        var saved = await db.Clientes.FindAsync(cliente.ID);
        Assert.NotNull(saved);
        Assert.Equal("Test Cliente", saved!.NomeCompleto);
    }

    [Fact]
    public async Task GetAllClientesAsync_ReturnsAllClientes()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Cliente>(db);
        var service = new ClienteService(repo);

        db.Clientes.AddRange(
            new Cliente { NomeCompleto = "Cliente 1" },
            new Cliente { NomeCompleto = "Cliente 2" }
        );
        await db.SaveChangesAsync();

        var result = await service.GetAllClientesAsync();

        Assert.Equal(2, result.Count);
        Assert.Contains(result, c => c.NomeCompleto == "Cliente 1");
        Assert.Contains(result, c => c.NomeCompleto == "Cliente 2");
    }

    [Fact]
    public async Task DeleteClienteAsync_RemovesFromDatabase()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Cliente>(db);
        var service = new ClienteService(repo);

        var cliente = new Cliente { NomeCompleto = "To Delete" };
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();

        await service.DeleteClienteAsync(cliente.ID);

        var deleted = await db.Clientes.FindAsync(cliente.ID);
        Assert.Null(deleted);
    }
}