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
        var service = new SocioRenewalService(personRepo);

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
        var service = new SocioRenewalService(personRepo);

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
        var service = new SocioRenewalService(personRepo);

        var person = new Person
        {
            NomeCompleto = "Active Member",
            Status = PersonStatus.Socio,  // Already active Socio
            TipoQuota = TipoQuota.Anual,
            DataAdesao = new DateTime(2023, 1, 1),
            DataVencimentoQuotas = new DateTime(2024, 1, 1),
            DataSuspensao = null  // No suspension (actively renewing)
        };

        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var now = new DateTime(2025, 10, 1);
        var (updated, newDue) = await service.RenewPersonAsync(person, now);

        Assert.Equal(PersonStatus.Socio, updated.Status);
        Assert.Null(updated.DataSuspensao);  // Should still be null
        Assert.NotNull(newDue);
        Assert.Equal(new DateTime(2026, 10, 1), newDue!.Value.Date);
    }

    [Fact]
    public async Task RenewPersonAsync_ClienteStatus_ThrowsException()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var service = new SocioRenewalService(personRepo);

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
}

