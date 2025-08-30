using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class SocioServiceTests
{
    [Fact]
    public async Task AddSocioAsync_SavesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Socio>(db);
        var service = new SocioService(repo);

        var socio = new Socio
        {
            NomeCompleto = "Test Socio",
            Email = "test@test.com",
            TipoQuota = TipoQuota.Anual
        };

        await service.AddSocioAsync(socio);

        // Verify it was saved with an ID
        Assert.NotEqual(0, socio.ID);
        Assert.Equal("Test Socio", socio.NomeCompleto);

        var saved = await db.Socios.FindAsync(socio.ID);
        Assert.NotNull(saved);
        Assert.Equal("Test Socio", saved!.NomeCompleto);
    }

    [Fact]
    public async Task GetAllSociosAsync_ReturnsAllSocios()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Socio>(db);
        var service = new SocioService(repo);

        db.Socios.AddRange(
            new Socio { NomeCompleto = "Socio 1" },
            new Socio { NomeCompleto = "Socio 2" }
        );
        await db.SaveChangesAsync();

        var result = await service.GetAllSociosAsync();

        Assert.Equal(2, result.Count);
        Assert.Contains(result, s => s.NomeCompleto == "Socio 1");
        Assert.Contains(result, s => s.NomeCompleto == "Socio 2");
    }

    [Fact]
    public async Task DeleteSocioAsync_RemovesFromDatabase()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Socio>(db);
        var service = new SocioService(repo);

        var socio = new Socio { NomeCompleto = "To Delete" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        await service.DeleteSocioAsync(socio.ID);

        var deleted = await db.Socios.FindAsync(socio.ID);
        Assert.Null(deleted);
    }
}