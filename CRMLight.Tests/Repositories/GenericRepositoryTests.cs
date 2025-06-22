using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Repositories;

public class GenericRepositoryTests
{
    [Fact]
    public async Task CreateAsync_SavesEntityWithId()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Socio>(db);
        var socio = new Socio { NomeCompleto = "Test" };

        var result = await repository.CreateAsync(socio);

        Assert.NotEqual(0, result.ID);
        Assert.Equal("Test", result.NomeCompleto);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectEntity()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Socio>(db);
        var socio = new Socio { NomeCompleto = "Find Me" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        var result = await repository.GetByIdAsync(socio.ID);

        Assert.NotNull(result);
        Assert.Equal("Find Me", result!.NomeCompleto);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllEntities()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Cliente>(db);
        db.Clientes.AddRange([
            new Cliente { NomeCompleto = "Cliente 1" },
            new Cliente { NomeCompleto = "Cliente 2" },
            new Cliente { NomeCompleto = "Cliente 3" }
        ]);
        await db.SaveChangesAsync();

        var result = await repository.GetAllAsync();

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task DeleteAsync_RemovesEntity()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Socio>(db);
        var socio = new Socio { NomeCompleto = "Delete Me" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        var deleted = await repository.DeleteAsync(socio.ID);
        var check = await db.Socios.FindAsync(socio.ID);

        Assert.NotNull(deleted);
        Assert.Null(check);
    }
}