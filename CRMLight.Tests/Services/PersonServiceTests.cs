using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;

namespace CRMLight.Tests.Services;

/// <summary>
/// Comprehensive tests for PersonService covering CRUD, status management, filtering, and validation.
/// </summary>
public class PersonServiceTests
{
    private readonly Mock<ILogger<PersonService>> _mockLogger = new();

    private (PersonService service, AppDbContext db, IDisposable conn) CreateService()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        var personRepo = new GenericRepository<Person>(db);
        var service = new PersonService(personRepo, db, _mockLogger.Object);
        return (service, db, conn);
    }

    // ==================== CRUD Tests ====================

    [Fact]
    public async Task AddPersonAsync_ValidPerson_AddsToDatabase()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "João Silva",
            Status = PersonStatus.Cliente,
            Email = "joao@example.com",
            NIF = "123456789"
        };

        var result = await service.AddPersonAsync(person);

        Assert.NotEqual(0, result.ID);
        Assert.Equal("João Silva", result.NomeCompleto);
        Assert.Equal(PersonStatus.Cliente, result.Status);

        var saved = await db.Persons.FindAsync(result.ID);
        Assert.NotNull(saved);
        Assert.Equal("João Silva", saved!.NomeCompleto);
    }

    [Fact]
    public async Task GetPersonByIdAsync_ExistingPerson_ReturnsCorrectPerson()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person { NomeCompleto = "Maria Santos", Status = PersonStatus.Cliente };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var retrieved = await service.GetPersonByIdAsync(person.ID);

        Assert.NotNull(retrieved);
        Assert.Equal("Maria Santos", retrieved!.NomeCompleto);
        Assert.Equal(person.ID, retrieved.ID);
    }

    [Fact]
    public async Task GetPersonByIdAsync_NonExistingPerson_ReturnsNull()
    {
        var (service, _, conn) = CreateService();
        using var _ = conn;

        var retrieved = await service.GetPersonByIdAsync(9999);

        Assert.Null(retrieved);
    }

    [Fact]
    public async Task UpdatePersonAsync_ExistingPerson_UpdatesSuccessfully()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person { NomeCompleto = "Ana Costa", Status = PersonStatus.Cliente };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        person.Email = "ana.costa@example.com";
        person.Telemovel = "912345678";
        person.ModifiedUtc = DateTime.UtcNow; // Set modified date

        var (updated, wasUpdated) = await service.UpdatePersonAsync(person);

        Assert.True(wasUpdated);
        Assert.Equal("ana.costa@example.com", updated.Email);
        Assert.Equal("912345678", updated.Telemovel);
        // ModifiedUtc is set by the service during status changes, not regular updates
    }

    [Fact]
    public async Task DeletePersonAsync_ExistingPerson_SoftDeletesSuccessfully()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person { NomeCompleto = "João Silva", Status = PersonStatus.Cliente };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var deleted = await service.DeletePersonAsync(person.ID);

        Assert.NotNull(deleted); // Returns the deleted person
        Assert.NotNull(deleted.DeletedAt); // Verify DeletedAt is set

        // Verify soft delete persisted to database
        var deletedPerson = await db.Persons.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.ID == person.ID);
        Assert.NotNull(deletedPerson);
        Assert.NotNull(deletedPerson.DeletedAt);

        // Note: GetPersonByIdAsync uses FindAsync which bypasses query filters
        // In real usage, GetAllPersonsAsync and filtered queries will exclude soft-deleted entities
    }

    // ==================== Status-Based Filtering Tests ====================

    [Fact]
    public async Task GetActiveMembersAsync_ReturnsOnlySocios()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        db.Persons.AddRange(
            new Person { NomeCompleto = "Socio 1", Status = PersonStatus.Socio },
            new Person { NomeCompleto = "Socio 2", Status = PersonStatus.Socio },
            new Person { NomeCompleto = "Cliente 1", Status = PersonStatus.Cliente },
            new Person { NomeCompleto = "Inactive 1", Status = PersonStatus.Inactive }
        );
        await db.SaveChangesAsync();

        var socios = await service.GetActiveMembersAsync();

        Assert.Equal(2, socios.Count);
        Assert.All(socios, s => Assert.Equal(PersonStatus.Socio, s.Status));
    }

    [Fact]
    public async Task GetClientesAsync_ReturnsOnlyClientes()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        db.Persons.AddRange(
            new Person { NomeCompleto = "Socio 1", Status = PersonStatus.Socio },
            new Person { NomeCompleto = "Cliente 1", Status = PersonStatus.Cliente },
            new Person { NomeCompleto = "Cliente 2", Status = PersonStatus.Cliente },
            new Person { NomeCompleto = "Inactive 1", Status = PersonStatus.Inactive }
        );
        await db.SaveChangesAsync();

        var clientes = await service.GetClientesAsync();

        Assert.Equal(2, clientes.Count);
        Assert.All(clientes, c => Assert.Equal(PersonStatus.Cliente, c.Status));
    }

    [Fact]
    public async Task GetInactiveMembersAsync_ReturnsOnlyInactive()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        db.Persons.AddRange(
            new Person { NomeCompleto = "Socio 1", Status = PersonStatus.Socio },
            new Person { NomeCompleto = "Cliente 1", Status = PersonStatus.Cliente },
            new Person { NomeCompleto = "Inactive 1", Status = PersonStatus.Inactive },
            new Person { NomeCompleto = "Inactive 2", Status = PersonStatus.Inactive }
        );
        await db.SaveChangesAsync();

        var inactive = await service.GetInactiveMembersAsync();

        Assert.Equal(2, inactive.Count);
        Assert.All(inactive, i => Assert.Equal(PersonStatus.Inactive, i.Status));
    }

    [Fact]
    public async Task GetRecentlyInactiveMembersAsync_ReturnsOnlyRecentlyInactive()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var now = DateTime.UtcNow;
        db.Persons.AddRange(
            new Person
            {
                NomeCompleto = "Recent Inactive",
                Status = PersonStatus.Inactive,
                DataSuspensao = now.AddDays(-30) // 30 days ago
            },
            new Person
            {
                NomeCompleto = "Old Inactive",
                Status = PersonStatus.Inactive,
                DataSuspensao = now.AddDays(-100) // 100 days ago
            },
            new Person
            {
                NomeCompleto = "Socio",
                Status = PersonStatus.Socio
            }
        );
        await db.SaveChangesAsync();

        var recent = await service.GetRecentlyInactiveMembersAsync(90);

        Assert.Single(recent);
        Assert.Equal("Recent Inactive", recent[0].NomeCompleto);
    }

    [Fact]
    public async Task GetOverdueMembersAsync_ReturnsOnlyOverdueSocios()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var today = DateTime.Today;
        db.Persons.AddRange(
            new Person
            {
                NomeCompleto = "Overdue Socio",
                Status = PersonStatus.Socio,
                TipoQuota = TipoQuota.Anual,
                DataVencimentoQuotas = today.AddDays(-10) // 10 days overdue
            },
            new Person
            {
                NomeCompleto = "Current Socio",
                Status = PersonStatus.Socio,
                TipoQuota = TipoQuota.Anual,
                DataVencimentoQuotas = today.AddDays(30) // 30 days until due
            },
            new Person
            {
                NomeCompleto = "Cliente",
                Status = PersonStatus.Cliente
            }
        );
        await db.SaveChangesAsync();

        var overdue = await service.GetOverdueMembersAsync();

        Assert.Single(overdue);
        Assert.Equal("Overdue Socio", overdue[0].NomeCompleto);
        Assert.True(overdue[0].IsQuotaOverdue);
    }

    // ==================== Promotion Tests ====================

    [Fact]
    public async Task PromoteToSocioAsync_ClienteToSocio_SuccessfullyPromotes()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Test Cliente",
            Status = PersonStatus.Cliente
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var dataAdesao = new DateTime(2025, 1, 1);
        var promoted = await service.PromoteToSocioAsync(
            person.ID,
            dataAdesao,
            TipoQuota.Anual,
            null);

        Assert.Equal(PersonStatus.Socio, promoted.Status);
        Assert.Equal(dataAdesao, promoted.DataAdesao);
        Assert.Equal(TipoQuota.Anual, promoted.TipoQuota);
        Assert.NotNull(promoted.DataVencimentoQuotas);
        Assert.Equal(dataAdesao.AddMonths(12), promoted.DataVencimentoQuotas!.Value);
        Assert.Null(promoted.DataSuspensao);
        Assert.NotNull(promoted.StatusHistory);
    }

    [Fact]
    public async Task PromoteToSocioAsync_InactiveToSocio_SuccessfullyPromotes()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Test Inactive",
            Status = PersonStatus.Inactive,
            DataAdesao = new DateTime(2023, 1, 1), // Original join date
            DataSuspensao = new DateTime(2024, 6, 1)
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var dataAdesao = new DateTime(2025, 1, 1);
        var promoted = await service.PromoteToSocioAsync(
            person.ID,
            dataAdesao,
            TipoQuota.Semestral,
            null);

        Assert.Equal(PersonStatus.Socio, promoted.Status);
        Assert.Equal(new DateTime(2023, 1, 1), promoted.DataAdesao); // Preserved original join date
        Assert.Equal(TipoQuota.Semestral, promoted.TipoQuota);
        Assert.NotNull(promoted.DataVencimentoQuotas);
        Assert.Null(promoted.DataSuspensao);
    }

    [Fact]
    public async Task PromoteToSocioAsync_WithCustomQuota_UsesCustomAmount()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Test Cliente",
            Status = PersonStatus.Cliente
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var customAmount = 5000; // 50.00 EUR
        var promoted = await service.PromoteToSocioAsync(
            person.ID,
            DateTime.Today,
            TipoQuota.Anual,
            customAmount);

        Assert.Equal(customAmount, promoted.ValorQuotas);
    }

    [Fact]
    public async Task PromoteToSocioAsync_AlreadySocio_ThrowsException()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Already Socio",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Anual,
            DataAdesao = DateTime.Today.AddYears(-1)
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.PromoteToSocioAsync(person.ID, DateTime.Today, TipoQuota.Anual, null));
    }

    [Fact]
    public async Task PromoteToSocioAsync_NonExistentPerson_ThrowsException()
    {
        var (service, _, conn) = CreateService();
        using var _ = conn;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.PromoteToSocioAsync(9999, DateTime.Today, TipoQuota.Anual, null));
    }

    // ==================== Demotion Tests ====================

    [Fact]
    public async Task DemoteToClienteAsync_SocioToCliente_SuccessfullyDemotes()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Test Socio",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Anual,
            DataAdesao = new DateTime(2023, 1, 1),
            DataVencimentoQuotas = DateTime.Today.AddMonths(6)
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var reason = "Requested cancellation";
        var demoted = await service.DemoteToClienteAsync(person.ID, reason);

        Assert.Equal(PersonStatus.Cliente, demoted.Status);
        Assert.Null(demoted.DataVencimentoQuotas);
        Assert.Null(demoted.TipoQuota);
        Assert.NotNull(demoted.DataSuspensao);
        Assert.Equal(new DateTime(2023, 1, 1), demoted.DataAdesao); // Preserved
        Assert.NotNull(demoted.StatusHistory);
        Assert.Contains("Cliente", demoted.StatusHistory);
        Assert.Contains(reason, demoted.StatusHistory);
    }

    [Fact]
    public async Task DemoteToClienteAsync_AlreadyCliente_ThrowsException()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Already Cliente",
            Status = PersonStatus.Cliente
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DemoteToClienteAsync(person.ID, "Test reason"));
    }

    [Fact]
    public async Task DemoteToInactiveAsync_SocioToInactive_SuccessfullyDemotes()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Test Socio",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Anual,
            DataAdesao = new DateTime(2023, 1, 1),
            DataVencimentoQuotas = DateTime.Today.AddDays(-30) // Overdue
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var reason = "Quota expired";
        var demoted = await service.DemoteToInactiveAsync(person.ID, reason);

        Assert.Equal(PersonStatus.Inactive, demoted.Status);
        Assert.NotNull(demoted.DataSuspensao);
        // Quota fields preserved for historical record
        Assert.Equal(TipoQuota.Anual, demoted.TipoQuota);
        Assert.NotNull(demoted.DataVencimentoQuotas);
        Assert.Equal(new DateTime(2023, 1, 1), demoted.DataAdesao);
        Assert.NotNull(demoted.StatusHistory);
        Assert.Contains("Inactive", demoted.StatusHistory);
    }

    [Fact]
    public async Task DemoteToInactiveAsync_AlreadyInactive_ThrowsException()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Already Inactive",
            Status = PersonStatus.Inactive
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DemoteToInactiveAsync(person.ID, "Test reason"));
    }

    // ==================== Auto-Demotion Tests ====================

    [Fact]
    public async Task AutoDemoteOverdueMembersAsync_OverdueMembers_DemotesAll()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var today = DateTime.Today;
        db.Persons.AddRange(
            new Person
            {
                NomeCompleto = "Overdue 1",
                Status = PersonStatus.Socio,
                TipoQuota = TipoQuota.Anual,
                DataVencimentoQuotas = today.AddDays(-15) // 15 days overdue (1-29 range)
            },
            new Person
            {
                NomeCompleto = "Overdue 2",
                Status = PersonStatus.Socio,
                TipoQuota = TipoQuota.Semestral,
                DataVencimentoQuotas = today.AddDays(-25) // 25 days overdue (1-29 range)
            },
            new Person
            {
                NomeCompleto = "Current",
                Status = PersonStatus.Socio,
                TipoQuota = TipoQuota.Anual,
                DataVencimentoQuotas = today.AddDays(30) // Not overdue
            }
        );
        await db.SaveChangesAsync();

        var demoted = await service.AutoDemoteOverdueMembersAsync();

        Assert.Equal(2, demoted.Count);
        Assert.All(demoted, p => Assert.Equal(PersonStatus.Inactive, p.Status));
        Assert.All(demoted, p => Assert.NotNull(p.DataSuspensao));
    }

    [Fact]
    public async Task AutoDemoteOverdueMembersAsync_GracePeriod_RespectsThreshold()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var today = DateTime.Today;
        db.Persons.AddRange(
            new Person
            {
                NomeCompleto = "Within Grace",
                Status = PersonStatus.Socio,
                TipoQuota = TipoQuota.Anual,
                DataVencimentoQuotas = today.AddDays(-20) // 20 days overdue (will be demoted to Inactive)
            },
            new Person
            {
                NomeCompleto = "Beyond Grace",
                Status = PersonStatus.Socio,
                TipoQuota = TipoQuota.Anual,
                DataVencimentoQuotas = today.AddDays(-40) // 40 days overdue (will be archived to Cliente, not demoted)
            }
        );
        await db.SaveChangesAsync();

        // Only the 20-day overdue member should be demoted to Inactive
        // The 40-day overdue member is past the archive threshold
        var demoted = await service.AutoDemoteOverdueMembersAsync();

        Assert.Single(demoted);
        Assert.Equal("Within Grace", demoted[0].NomeCompleto);
    }

    // ==================== Quota Management Tests ====================

    [Fact]
    public void RollbackQuotaPeriod_ValidQuota_CalculatesCorrectly()
    {
        var person = new Person
        {
            TipoQuota = TipoQuota.Anual,
            DataVencimentoQuotas = new DateTime(2027, 6, 15) // Future date that will still be future after rollback
        };

        var newDue = PersonService.RollbackQuotaPeriod(person);

        Assert.NotNull(newDue);
        Assert.Equal(new DateTime(2026, 6, 15), newDue!.Value);
    }

    [Fact]
    public void RollbackQuotaPeriod_RollbackToPast_ReturnsNull()
    {
        var person = new Person
        {
            TipoQuota = TipoQuota.Anual,
            DataVencimentoQuotas = new DateTime(2024, 1, 1) // Past date
        };

        var newDue = PersonService.RollbackQuotaPeriod(person);

        Assert.Null(newDue);
    }

    [Fact]
    public async Task RollbackQuotaPeriodAndSaveAsync_ValidQuota_UpdatesDatabase()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var baseDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var originalDue = baseDate.AddMonths(12);
        var expectedDue = baseDate.AddMonths(6);

        var person = new Person
        {
            NomeCompleto = "Test Socio",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Semestral,
            DataVencimentoQuotas = originalDue
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var updated = await service.RollbackQuotaPeriodAndSaveAsync(person);

        Assert.Equal(expectedDue, updated.DataVencimentoQuotas!.Value);
        Assert.NotNull(updated.ModifiedUtc);
    }

    // ==================== Status History Tests ====================

    [Fact]
    public async Task PromoteToSocioAsync_CreatesStatusHistoryEntry()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Test Person",
            Status = PersonStatus.Cliente
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        await service.PromoteToSocioAsync(person.ID, DateTime.Today, TipoQuota.Anual, null);

        var updated = await db.Persons.FindAsync(person.ID);
        Assert.NotNull(updated!.StatusHistory);

        var history = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(updated.StatusHistory!);
        Assert.NotNull(history);
        Assert.Single(history!);
        Assert.Equal("Cliente", history[0]["From"]);
        Assert.Equal("Socio", history[0]["To"]);
        Assert.Contains("Promoted", history[0]["Reason"]);
    }

    [Fact]
    public async Task MultipleStatusChanges_AppendsToStatusHistory()
    {
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var person = new Person
        {
            NomeCompleto = "Test Person",
            Status = PersonStatus.Cliente
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        // Cliente → Socio
        await service.PromoteToSocioAsync(person.ID, DateTime.Today, TipoQuota.Anual, null);

        // Socio → Inactive
        await service.DemoteToInactiveAsync(person.ID, "Quota expired");

        // Inactive → Socio (renewal/reactivation)
        // Reload to get current state, then promote again (Inactive can be promoted)
        await service.PromoteToSocioAsync(person.ID, DateTime.Today, TipoQuota.Anual, null);

        var final = await db.Persons.FindAsync(person.ID);
        var history = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(final!.StatusHistory!);

        Assert.NotNull(history);
        Assert.Equal(3, history!.Count); // Three status changes
    }

    // ==================== Helper Property Tests ====================

    [Fact]
    public void IsSocio_SocioStatus_ReturnsTrue()
    {
        var person = new Person { Status = PersonStatus.Socio };
        Assert.True(person.IsSocio);
    }

    [Fact]
    public void IsCliente_ClienteStatus_ReturnsTrue()
    {
        var person = new Person { Status = PersonStatus.Cliente };
        Assert.True(person.IsCliente);
    }

    [Fact]
    public void IsInactive_InactiveStatus_ReturnsTrue()
    {
        var person = new Person { Status = PersonStatus.Inactive };
        Assert.True(person.IsInactive);
    }

    [Fact]
    public void IsQuotaOverdue_OverdueQuota_ReturnsTrue()
    {
        var person = new Person
        {
            Status = PersonStatus.Socio,
            DataVencimentoQuotas = DateTime.Today.AddDays(-10)
        };
        Assert.True(person.IsQuotaOverdue);
    }

    [Fact]
    public void DaysOverdue_OverdueQuota_CalculatesCorrectly()
    {
        var person = new Person
        {
            Status = PersonStatus.Socio,
            DataVencimentoQuotas = DateTime.Today.AddDays(-15)
        };
        Assert.Equal(15, person.DaysOverdue);
    }
}
