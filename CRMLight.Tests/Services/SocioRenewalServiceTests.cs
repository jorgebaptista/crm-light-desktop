using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class SocioRenewalServiceTests
{
    [Fact]
    public async Task RenewAsync_FromPastDue_MovesFromToday_ByQuotaType()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Socio>(db);
        var service = new SocioRenewalService(repo);

        var socio = new Socio
        {
            NomeCompleto = "Test",
            TipoQuota = TipoQuota.Anual,
            DataAdesao = new DateTime(2023, 1, 1),
            DataVencimentoQuotas = new DateTime(2024, 1, 1)
        };

        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        var now = new DateTime(2025, 10, 1);
        var (updated, newDue) = await service.RenewAsync(socio, now);

        Assert.NotNull(newDue);
        Assert.Equal(new DateTime(2026, 10, 1), newDue!.Value.Date);
        var reloaded = await db.Socios.FindAsync(updated.ID);
        Assert.Equal(new DateTime(2026, 10, 1), reloaded!.DataVencimentoQuotas!.Value.Date);
    }

    [Fact]
    public async Task RenewAsync_FromFutureDue_ExtendsFromExisting()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Socio>(db);
        var service = new SocioRenewalService(repo);

        var socio = new Socio
        {
            NomeCompleto = "Test",
            TipoQuota = TipoQuota.Semestral,
            DataAdesao = new DateTime(2025, 1, 1),
            DataVencimentoQuotas = new DateTime(2025, 12, 1)
        };

        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        var now = new DateTime(2025, 10, 1);
        var (updated, newDue) = await service.RenewAsync(socio, now);

        Assert.NotNull(newDue);
        // from existing 2025-12-01 add 6 months -> 2026-06-01
        Assert.Equal(new DateTime(2026, 6, 1), newDue!.Value.Date);
    }
}

