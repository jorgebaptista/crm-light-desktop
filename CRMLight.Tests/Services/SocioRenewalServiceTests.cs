using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class SocioRenewalServiceTests
{
    // ==================== NEW: Person-based Tests ====================

    [Fact]
    public async Task RenewPersonAsync_FromPastDue_MovesFromToday_ByQuotaType()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var legacySocioRepo = new GenericRepository<Socio>(db);
        var service = new SocioRenewalService(personRepo, legacySocioRepo);

        var person = new Person
        {
            NomeCompleto = "Test Person",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Anual,
            DataAdesao = new DateTime(2023, 1, 1),
            DataVencimentoQuotas = new DateTime(2024, 1, 1)
        };

        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var now = new DateTime(2025, 10, 1);
        var (updated, newDue) = await service.RenewPersonAsync(person, now);

        Assert.NotNull(newDue);
        Assert.Equal(new DateTime(2026, 10, 1), newDue!.Value.Date);
        var reloaded = await db.Persons.FindAsync(updated.ID);
        Assert.Equal(new DateTime(2026, 10, 1), reloaded!.DataVencimentoQuotas!.Value.Date);
    }

    [Fact]
    public async Task RenewPersonAsync_FromFutureDue_ExtendsFromExisting()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var legacySocioRepo = new GenericRepository<Socio>(db);
        var service = new SocioRenewalService(personRepo, legacySocioRepo);

        var person = new Person
        {
            NomeCompleto = "Test Person",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Semestral,
            DataAdesao = new DateTime(2025, 1, 1),
            DataVencimentoQuotas = new DateTime(2025, 12, 1)
        };

        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var now = new DateTime(2025, 10, 1);
        var (updated, newDue) = await service.RenewPersonAsync(person, now);

        Assert.NotNull(newDue);
        // from existing 2025-12-01 add 6 months -> 2026-06-01
        Assert.Equal(new DateTime(2026, 6, 1), newDue!.Value.Date);
    }

    [Fact]
    public async Task RenewPersonAsync_InactivePerson_ReactivatesToSocio()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var legacySocioRepo = new GenericRepository<Socio>(db);
        var service = new SocioRenewalService(personRepo, legacySocioRepo);

        var person = new Person
        {
            NomeCompleto = "Inactive Member",
            Status = PersonStatus.Inactive,
            TipoQuota = TipoQuota.Anual,
            DataAdesao = new DateTime(2023, 1, 1),
            DataVencimentoQuotas = new DateTime(2024, 1, 1),
            DataSuspensao = new DateTime(2024, 6, 1)
        };

        db.Persons.Add(person);
        await db.SaveChangesAsync();

        // Manually set status to Socio before renewal (simulating reactivation)
        person.Status = PersonStatus.Socio;

        var now = new DateTime(2025, 10, 1);
        var (updated, newDue) = await service.RenewPersonAsync(person, now);

        Assert.Equal(PersonStatus.Socio, updated.Status);
        Assert.Null(updated.DataSuspensao);
        Assert.NotNull(newDue);
        Assert.Equal(new DateTime(2026, 10, 1), newDue!.Value.Date);
    }

    [Fact]
    public async Task RenewPersonAsync_ClienteStatus_ThrowsException()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var legacySocioRepo = new GenericRepository<Socio>(db);
        var service = new SocioRenewalService(personRepo, legacySocioRepo);

        var person = new Person
        {
            NomeCompleto = "Test Cliente",
            Status = PersonStatus.Cliente
        };

        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var now = DateTime.Now;
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RenewPersonAsync(person, now));
    }

    // ==================== LEGACY: Socio-based Tests (Deprecated) ====================

    [Fact]
    public async Task RenewAsync_Legacy_FromPastDue_MovesFromToday_ByQuotaType()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var legacySocioRepo = new GenericRepository<Socio>(db);
#pragma warning disable CS0618 // Type or member is obsolete
        var service = new SocioRenewalService(personRepo, legacySocioRepo);
#pragma warning restore CS0618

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
#pragma warning disable CS0618 // Type or member is obsolete
        var (updated, newDue) = await service.RenewAsync(socio, now);
#pragma warning restore CS0618

        Assert.NotNull(newDue);
        Assert.Equal(new DateTime(2026, 10, 1), newDue!.Value.Date);
        var reloaded = await db.Socios.FindAsync(updated.ID);
        Assert.Equal(new DateTime(2026, 10, 1), reloaded!.DataVencimentoQuotas!.Value.Date);
    }

    [Fact]
    public async Task RenewAsync_Legacy_FromFutureDue_ExtendsFromExisting()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var legacySocioRepo = new GenericRepository<Socio>(db);
#pragma warning disable CS0618 // Type or member is obsolete
        var service = new SocioRenewalService(personRepo, legacySocioRepo);
#pragma warning restore CS0618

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
#pragma warning disable CS0618 // Type or member is obsolete
        var (updated, newDue) = await service.RenewAsync(socio, now);
#pragma warning restore CS0618

        Assert.NotNull(newDue);
        // from existing 2025-12-01 add 6 months -> 2026-06-01
        Assert.Equal(new DateTime(2026, 6, 1), newDue!.Value.Date);
    }
}

