using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Tests for Person status transitions (Socio → Inactive → Cliente).
/// Verifies business rules for automatic status changes based on time and quota expiration.
/// </summary>
public class PersonStatusTransitionsTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly PersonService _personService;
    private readonly ILogger<PersonService> _logger;

    public PersonStatusTransitionsTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        _logger = new LoggerFactory().CreateLogger<PersonService>();
        var repo = new Core.Repositories.GenericRepository<Person>(_dbContext);
        _personService = new PersonService(repo, _dbContext, _logger);
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task Socio_WithExpiredQuota_ShouldBeMarkedInactive_AfterGracePeriod()
    {
        // Arrange: Create a Socio with expired quota (past due date)
        var expiredSocio = new Person
        {
            NomeCompleto = "João Silva",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Semestral,
            DataAdesao = DateTime.Today.AddMonths(-12),
            DataVencimentoQuotas = DateTime.Today.AddDays(-31), // Expired 31 days ago (beyond 30-day grace)
            Email = "joao@example.com"
        };
        await _personService.AddPersonAsync(expiredSocio);

        // Act: Run auto-demotion with 30-day grace period
        var demoted = await _personService.AutoDemoteOverdueMembersAsync(gracePeriodDays: 30);

        // Assert: Person should be demoted to Inactive
        Assert.Single(demoted);
        var updated = await _personService.GetPersonByIdAsync(expiredSocio.ID);
        Assert.NotNull(updated);
        Assert.Equal(PersonStatus.Inactive, updated.Status);
        Assert.NotNull(updated.DataSuspensao); // Suspension date set
        Assert.NotNull(updated.StatusHistory); // Status change logged
        Assert.Contains("auto-demoted", updated.StatusHistory, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Socio_WithRecentlyExpiredQuota_ShouldNotBeMarkedInactive_WithinGracePeriod()
    {
        // Arrange: Create a Socio with recently expired quota (within grace period)
        var recentlyExpired = new Person
        {
            NomeCompleto = "Maria Costa",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Anual,
            DataAdesao = DateTime.Today.AddMonths(-12),
            DataVencimentoQuotas = DateTime.Today.AddDays(-15), // Expired only 15 days ago (within 30-day grace)
            Email = "maria@example.com"
        };
        await _personService.AddPersonAsync(recentlyExpired);

        // Act: Run auto-demotion with 30-day grace period
        var demoted = await _personService.AutoDemoteOverdueMembersAsync(gracePeriodDays: 30);

        // Assert: Person should NOT be demoted (still within grace period)
        Assert.Empty(demoted);
        var updated = await _personService.GetPersonByIdAsync(recentlyExpired.ID);
        Assert.NotNull(updated);
        Assert.Equal(PersonStatus.Socio, updated.Status); // Still Socio
        Assert.Null(updated.DataSuspensao); // No suspension
    }

    [Fact]
    public async Task Inactive_Member_OlderThanThreshold_ShouldBecomeCliente()
    {
        // Arrange: Create an Inactive person suspended 91 days ago
        var longInactive = new Person
        {
            NomeCompleto = "António Pereira",
            Status = PersonStatus.Inactive,
            DataAdesao = DateTime.Today.AddYears(-2),
            DataSuspensao = DateTime.UtcNow.AddDays(-91), // Inactive for 91 days
            Email = "antonio@example.com"
        };
        await _personService.AddPersonAsync(longInactive);

        // Act: Demote inactive members older than 90 days to Cliente
        var recentlyInactive = await _personService.GetRecentlyInactiveMembersAsync(daysThreshold: 90);
        var oldInactive = await _personService.GetInactiveMembersAsync();
        var shouldBeDemoted = oldInactive.Except(recentlyInactive).ToList();

        // Assert: Person should be in the list of old inactive members
        Assert.Contains(shouldBeDemoted, p => p.ID == longInactive.ID);

        // Manually demote (this would be done by background job)
        foreach (var person in shouldBeDemoted)
        {
            await _personService.DemoteToClienteAsync(person.ID, "Inactive for more than 90 days");
        }

        // Verify demotion
        var updated = await _personService.GetPersonByIdAsync(longInactive.ID);
        Assert.NotNull(updated);
        Assert.Equal(PersonStatus.Cliente, updated.Status);
        Assert.Null(updated.DataVencimentoQuotas); // Quota fields cleared
        Assert.Null(updated.TipoQuota);
    }

    [Fact]
    public async Task Inactive_Member_RecentlySuspended_ShouldRemainInactive()
    {
        // Arrange: Create an Inactive person suspended only 30 days ago
        var recentInactive = new Person
        {
            NomeCompleto = "Rita Santos",
            Status = PersonStatus.Inactive,
            DataAdesao = DateTime.Today.AddMonths(-6),
            DataSuspensao = DateTime.UtcNow.AddDays(-30), // Inactive for only 30 days
            Email = "rita@example.com"
        };
        await _personService.AddPersonAsync(recentInactive);

        // Act: Get recently inactive members (within 90 days)
        var recentlyInactive = await _personService.GetRecentlyInactiveMembersAsync(daysThreshold: 90);

        // Assert: Person should be in recently inactive list (not ready for demotion)
        Assert.Contains(recentlyInactive, p => p.ID == recentInactive.ID);
        Assert.Equal(PersonStatus.Inactive, recentInactive.Status);
    }

    [Fact]
    public async Task Manual_DemotionToInactive_ShouldPreserveQuotaFields()
    {
        // Arrange: Create an active Socio
        var socio = new Person
        {
            NomeCompleto = "Pedro Alves",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Anual,
            DataAdesao = DateTime.Today.AddMonths(-6),
            DataVencimentoQuotas = DateTime.Today.AddMonths(6), // Still valid
            ValorQuotas = 5000, // €50 custom amount
            Email = "pedro@example.com"
        };
        await _personService.AddPersonAsync(socio);

        // Act: Manually demote to Inactive (e.g., member requested pause)
        await _personService.DemoteToInactiveAsync(socio.ID, "Member requested temporary suspension");

        // Assert: Status changed but quota fields preserved for history
        var updated = await _personService.GetPersonByIdAsync(socio.ID);
        Assert.NotNull(updated);
        Assert.Equal(PersonStatus.Inactive, updated.Status);
        Assert.NotNull(updated.DataSuspensao);

        // Quota fields preserved for historical record
        Assert.Equal(TipoQuota.Anual, updated.TipoQuota);
        Assert.Equal(DateTime.Today.AddMonths(6).Date, updated.DataVencimentoQuotas!.Value.Date);
        Assert.Equal(5000, updated.ValorQuotas);
        Assert.Equal(DateTime.Today.AddMonths(-6).Date, updated.DataAdesao!.Value.Date);
    }

    [Fact]
    public async Task Manual_DemotionToCliente_ShouldClearQuotaFields()
    {
        // Arrange: Create an active Socio
        var socio = new Person
        {
            NomeCompleto = "Luís Fernandes",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Semestral,
            DataAdesao = DateTime.Today.AddMonths(-3),
            DataVencimentoQuotas = DateTime.Today.AddMonths(3),
            Email = "luis@example.com"
        };
        await _personService.AddPersonAsync(socio);

        // Act: Demote directly to Cliente (e.g., member cancels membership)
        await _personService.DemoteToClienteAsync(socio.ID, "Member cancelled membership");

        // Assert: Quota fields cleared
        var updated = await _personService.GetPersonByIdAsync(socio.ID);
        Assert.NotNull(updated);
        Assert.Equal(PersonStatus.Cliente, updated.Status);
        Assert.NotNull(updated.DataSuspensao);
        Assert.Null(updated.DataVencimentoQuotas); // Cleared
        Assert.Null(updated.TipoQuota); // Cleared
        // DataAdesao preserved for historical record
        Assert.NotNull(updated.DataAdesao);
    }

    [Fact]
    public async Task PromoteClienteToSocio_ShouldSetAllQuotaFields()
    {
        // Arrange: Create a Cliente
        var cliente = new Person
        {
            NomeCompleto = "Ana Rodrigues",
            Status = PersonStatus.Cliente,
            Email = "ana@example.com"
        };
        await _personService.AddPersonAsync(cliente);

        // Act: Promote to Socio with specific quota settings
        var promoted = await _personService.PromoteToSocioAsync(
            cliente.ID,
            dataAdesao: DateTime.Today,
            tipoQuota: TipoQuota.Anual,
            valorQuotasCustom: 4500 // €45 custom amount
        );

        // Assert: All quota fields populated
        Assert.Equal(PersonStatus.Socio, promoted.Status);
        Assert.Equal(DateTime.Today.Date, promoted.DataAdesao!.Value.Date);
        Assert.Equal(TipoQuota.Anual, promoted.TipoQuota);
        Assert.Equal(DateTime.Today.AddMonths(12).Date, promoted.DataVencimentoQuotas!.Value.Date);
        Assert.Equal(4500, promoted.ValorQuotas);
        Assert.Null(promoted.DataSuspensao); // Cleared on promotion
    }

    [Fact]
    public async Task ArchiveLongTermInactiveMembersAsync_ShouldDemoteOnlyOldInactive()
    {
        // Arrange: Create multiple Inactive members with different suspension dates
        var oldInactive1 = new Person
        {
            NomeCompleto = "Carlos Antunes",
            Status = PersonStatus.Inactive,
            DataAdesao = DateTime.Today.AddYears(-2),
            DataSuspensao = DateTime.Today.AddDays(-100), // 100 days ago
            TipoQuota = TipoQuota.Anual,
            DataVencimentoQuotas = DateTime.Today.AddMonths(-4),
            Email = "carlos@example.com"
        };
        var oldInactive2 = new Person
        {
            NomeCompleto = "Beatriz Oliveira",
            Status = PersonStatus.Inactive,
            DataAdesao = DateTime.Today.AddYears(-1),
            DataSuspensao = DateTime.Today.AddDays(-91), // 91 days ago (just over threshold)
            TipoQuota = TipoQuota.Semestral,
            DataVencimentoQuotas = DateTime.Today.AddMonths(-3),
            Email = "beatriz@example.com"
        };
        var recentInactive = new Person
        {
            NomeCompleto = "Diogo Martins",
            Status = PersonStatus.Inactive,
            DataAdesao = DateTime.Today.AddMonths(-8),
            DataSuspensao = DateTime.Today.AddDays(-60), // Only 60 days ago (within threshold)
            TipoQuota = TipoQuota.Anual,
            DataVencimentoQuotas = DateTime.Today.AddMonths(-2),
            Email = "diogo@example.com"
        };

        await _personService.AddPersonAsync(oldInactive1);
        await _personService.AddPersonAsync(oldInactive2);
        await _personService.AddPersonAsync(recentInactive);

        // Act: Archive members inactive for > 90 days
        var archivedCount = await _personService.ArchiveLongTermInactiveMembersAsync(daysThreshold: 90);

        // Assert: Only 2 old inactive members archived
        Assert.Equal(2, archivedCount);

        // Verify old inactive members were demoted to Cliente
        var carlos = await _personService.GetPersonByIdAsync(oldInactive1.ID);
        Assert.NotNull(carlos);
        Assert.Equal(PersonStatus.Cliente, carlos.Status);
        Assert.Null(carlos.TipoQuota); // Quota fields cleared
        Assert.Null(carlos.DataVencimentoQuotas);

        var beatriz = await _personService.GetPersonByIdAsync(oldInactive2.ID);
        Assert.NotNull(beatriz);
        Assert.Equal(PersonStatus.Cliente, beatriz.Status);
        Assert.Null(beatriz.TipoQuota);
        Assert.Null(beatriz.DataVencimentoQuotas);

        // Verify recent inactive member was NOT archived
        var diogo = await _personService.GetPersonByIdAsync(recentInactive.ID);
        Assert.NotNull(diogo);
        Assert.Equal(PersonStatus.Inactive, diogo.Status); // Still Inactive
        Assert.NotNull(diogo.TipoQuota); // Quota fields preserved
        Assert.NotNull(diogo.DataVencimentoQuotas);
    }

    [Fact]
    public async Task ArchiveLongTermInactiveMembersAsync_WithNoOldInactive_ReturnsZero()
    {
        // Arrange: Create only recent inactive members
        var recentInactive1 = new Person
        {
            NomeCompleto = "Fernanda Silva",
            Status = PersonStatus.Inactive,
            DataSuspensao = DateTime.Today.AddDays(-30),
            Email = "fernanda@example.com"
        };
        var recentInactive2 = new Person
        {
            NomeCompleto = "Gabriel Costa",
            Status = PersonStatus.Inactive,
            DataSuspensao = DateTime.Today.AddDays(-60),
            Email = "gabriel@example.com"
        };

        await _personService.AddPersonAsync(recentInactive1);
        await _personService.AddPersonAsync(recentInactive2);

        // Act: Try to archive with 90-day threshold
        var archivedCount = await _personService.ArchiveLongTermInactiveMembersAsync(daysThreshold: 90);

        // Assert: No members archived
        Assert.Equal(0, archivedCount);

        // Verify both remain Inactive
        var fernanda = await _personService.GetPersonByIdAsync(recentInactive1.ID);
        Assert.Equal(PersonStatus.Inactive, fernanda!.Status);

        var gabriel = await _personService.GetPersonByIdAsync(recentInactive2.ID);
        Assert.Equal(PersonStatus.Inactive, gabriel!.Status);
    }

    [Fact]
    public async Task ArchiveLongTermInactiveMembersAsync_PreservesDataAdesao()
    {
        // Arrange: Create old inactive member with historical data
        var oldInactive = new Person
        {
            NomeCompleto = "Helena Mendes",
            Status = PersonStatus.Inactive,
            DataAdesao = DateTime.Today.AddYears(-3), // Joined 3 years ago
            DataSuspensao = DateTime.Today.AddDays(-120),
            TipoQuota = TipoQuota.Anual,
            DataVencimentoQuotas = DateTime.Today.AddMonths(-4),
            ValorQuotas = 5000,
            Email = "helena@example.com"
        };
        await _personService.AddPersonAsync(oldInactive);

        // Act: Archive member
        var archivedCount = await _personService.ArchiveLongTermInactiveMembersAsync(daysThreshold: 90);

        // Assert: Member archived to Cliente
        Assert.Equal(1, archivedCount);

        var updated = await _personService.GetPersonByIdAsync(oldInactive.ID);
        Assert.NotNull(updated);
        Assert.Equal(PersonStatus.Cliente, updated.Status);

        // Quota fields cleared
        Assert.Null(updated.TipoQuota);
        Assert.Null(updated.DataVencimentoQuotas);
        Assert.Null(updated.ValorQuotas);

        // Historical DataAdesao preserved for records
        Assert.NotNull(updated.DataAdesao);
        Assert.Equal(DateTime.Today.AddYears(-3).Date, updated.DataAdesao!.Value.Date);
    }

    [Fact]
    public async Task GetAllMembersAsync_ReturnsOnlySociosAndInactive()
    {
        // Arrange: Create persons with different statuses
        var socio1 = new Person
        {
            NomeCompleto = "Alice Santos",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Anual,
            DataAdesao = DateTime.Today.AddMonths(-6),
            DataVencimentoQuotas = DateTime.Today.AddMonths(6),
            Email = "alice@example.com"
        };
        var socio2 = new Person
        {
            NomeCompleto = "Bruno Costa",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Semestral,
            DataAdesao = DateTime.Today.AddYears(-1),
            DataVencimentoQuotas = DateTime.Today.AddMonths(3),
            Email = "bruno@example.com"
        };
        var inactive = new Person
        {
            NomeCompleto = "Carlos Silva",
            Status = PersonStatus.Inactive,
            DataSuspensao = DateTime.Today.AddDays(-45),
            TipoQuota = TipoQuota.Semestral,
            DataVencimentoQuotas = DateTime.Today.AddDays(-45),
            Email = "carlos@example.com"
        };
        var cliente1 = new Person
        {
            NomeCompleto = "Diana Ribeiro",
            Status = PersonStatus.Cliente,
            Email = "diana@example.com"
        };
        var cliente2 = new Person
        {
            NomeCompleto = "Eduardo Lima",
            Status = PersonStatus.Cliente,
            Email = "eduardo@example.com"
        };

        await _personService.AddPersonAsync(socio1);
        await _personService.AddPersonAsync(socio2);
        await _personService.AddPersonAsync(inactive);
        await _personService.AddPersonAsync(cliente1);
        await _personService.AddPersonAsync(cliente2);

        // Act: Get all members (Socios + Inactive)
        var members = await _personService.GetAllMembersAsync();

        // Assert: Only Socios and Inactive returned, no Clientes
        Assert.Equal(3, members.Count);
        Assert.Contains(members, p => p.ID == socio1.ID);
        Assert.Contains(members, p => p.ID == socio2.ID);
        Assert.Contains(members, p => p.ID == inactive.ID);
        Assert.DoesNotContain(members, p => p.ID == cliente1.ID);
        Assert.DoesNotContain(members, p => p.ID == cliente2.ID);

        // Verify ordering by NomeCompleto
        Assert.Equal("Alice Santos", members[0].NomeCompleto);
        Assert.Equal("Bruno Costa", members[1].NomeCompleto);
        Assert.Equal("Carlos Silva", members[2].NomeCompleto);
    }
}
