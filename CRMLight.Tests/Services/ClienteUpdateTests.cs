using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class ClienteUpdateTests
{
    [Fact]
    public async Task UpdateClienteAsync_WithTrackedEntity_UpdatesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Cliente>(db);
        var service = new ClienteService(repo);

        // Create a client
        var originalCliente = new Cliente 
        { 
            NomeCompleto = "Original Name",
            Email = "original@test.com"
        };
        var created = await service.AddClienteAsync(originalCliente);

        // Load all clients (this will track them)
        var allClientes = await service.GetAllClientesAsync();

        // Create a "copy" like the UI does (this simulates the edit dialog scenario)
        var updatedCliente = new Cliente
        {
            ID = created.ID,
            NomeCompleto = "Updated Name",
            Email = "updated@test.com",
            CartaoCidadao = allClientes.First().CartaoCidadao,
            NIF = allClientes.First().NIF,
            DataNascimento = allClientes.First().DataNascimento,
            Morada = allClientes.First().Morada,
            Telemovel = allClientes.First().Telemovel,
            IBAN = allClientes.First().IBAN
        };

        // This should not throw tracking exception anymore
        var result = await service.UpdateClienteAsync(updatedCliente);

        // Verify the update worked
        Assert.Equal("Updated Name", result.NomeCompleto);
        Assert.Equal("updated@test.com", result.Email);

        // Verify in database
        var fromDb = await service.GetClienteByIdAsync(created.ID);
        Assert.NotNull(fromDb);
        Assert.Equal("Updated Name", fromDb!.NomeCompleto);
        Assert.Equal("updated@test.com", fromDb.Email);
    }
}