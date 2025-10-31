using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace CRMLight.Tests.Services;

/// <summary>
/// Tests for person status demotion workflows.
/// 
/// Validates the correct status transition flow:
/// - Any status → Cliente (manual demotion/archiving with cleared quota data)
/// - Automatic transitions: Overdue Socio → Inactive, Long-term Inactive → Cliente
/// </summary>
public class PersonDemotionWorkflowTests
{
    private readonly Mock<ILogger<PersonService>> _mockLogger = new();

    private (PersonService service, AppDbContext db, IDisposable conn) CreateService()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        var personRepo = new GenericRepository<Person>(db);
        var service = new PersonService(personRepo, db, _mockLogger.Object);
        return (service, db, conn);
    }

    [Fact]
    public async Task DemoteToInactive_ActiveSocio_SuspendsAndPreservesHistory()
    {
        // Arrange
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var socio = new Person
        {
            NomeCompleto = "João Silva",
            Status = PersonStatus.Socio,
            DataAdesao = DateTime.Today.AddYears(-1),
            TipoQuota = TipoQuota.Semestral,
            DataVencimentoQuotas = DateTime.Today.AddDays(-10),
            ValorQuotas = 3500
        };
        db.Persons.Add(socio);
        await db.SaveChangesAsync();

        // Act
        var result = await service.DemoteToInactiveAsync(socio.ID, "Manual suspension by admin");

        // Assert - Status changed to Inactive
        Assert.Equal(PersonStatus.Inactive, result.Status);

        // Assert - Membership history preserved
        Assert.NotNull(result.DataAdesao);
        Assert.NotNull(result.TipoQuota);
        Assert.NotNull(result.DataVencimentoQuotas);
        Assert.NotNull(result.ValorQuotas);
        Assert.NotNull(result.DataSuspensao);
    }

    [Fact]
    public async Task DemoteToCliente_InactiveMember_ArchivesAndClearsQuotaData()
    {
        // Arrange
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var inactive = new Person
        {
            NomeCompleto = "Maria Santos",
            Status = PersonStatus.Inactive,
            DataAdesao = DateTime.Today.AddYears(-1),
            TipoQuota = TipoQuota.Anual,
            DataVencimentoQuotas = DateTime.Today.AddDays(-40),
            DataSuspensao = DateTime.Today.AddDays(-35),
            ValorQuotas = 6000
        };
        db.Persons.Add(inactive);
        await db.SaveChangesAsync();

        // Act
        var result = await service.DemoteToClienteAsync(inactive.ID, "Long-term inactive archiving");

        // Assert - Status changed to Cliente
        Assert.Equal(PersonStatus.Cliente, result.Status);

        // Assert - DataAdesao preserved, quota fields cleared
        Assert.NotNull(result.DataAdesao);
        Assert.Null(result.TipoQuota);
        Assert.Null(result.DataVencimentoQuotas);
        Assert.Null(result.ValorQuotas);
        Assert.NotNull(result.DataSuspensao);
    }

    [Fact]
    public async Task DemoteToCliente_ShouldMoveToClientesList()
    {
        // Arrange
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var socio = new Person
        {
            NomeCompleto = "António Costa",
            Status = PersonStatus.Socio,
            DataAdesao = DateTime.Today.AddYears(-2),
            TipoQuota = TipoQuota.Semestral,
            DataVencimentoQuotas = DateTime.Today.AddDays(-5),
            ValorQuotas = 3500
        };
        db.Persons.Add(socio);
        await db.SaveChangesAsync();

        // Act - Demote Socio to Cliente
        await service.DemoteToClienteAsync(socio.ID, "Manual demotion to Cliente");

        // Assert - Person is in Cliente list
        var allPersons = await service.GetAllPersonsAsync();
        var clienteMembers = allPersons.Where(p => p.Status == PersonStatus.Cliente).ToList();

        Assert.Contains(clienteMembers, p => p.ID == socio.ID);
    }

    [Fact]
    public async Task PersonLifecycle_FollowsCorrectStatusTransitionPath()
    {
        // Arrange
        var (service, db, conn) = CreateService();
        using var _ = conn;

        // Start with a new Cliente
        var person = new Person
        {
            NomeCompleto = "Pedro Oliveira",
            Status = PersonStatus.Cliente,
            Email = "pedro@example.com"
        };
        db.Persons.Add(person);
        await db.SaveChangesAsync();
        var originalId = person.ID;

        // Act & Assert - Follow the complete lifecycle

        // Step 1: Cliente → Socio (promotion)
        var socio = await service.PromoteToSocioAsync(
            person.ID,
            dataAdesao: DateTime.Today,
            tipoQuota: TipoQuota.Semestral,
            valorQuotasCustom: 3500
        );
        Assert.Equal(PersonStatus.Socio, socio.Status);

        // Step 2: Socio → Cliente (manual demotion)
        var demoted = await service.DemoteToClienteAsync(socio.ID, "Manual demotion");
        Assert.Equal(PersonStatus.Cliente, demoted.Status);

        // Verify all transitions used the same person record
        Assert.Equal(originalId, demoted.ID);
    }

    [Fact]
    public async Task AutomaticDemotion_OverdueSocio_MovesToInactive()
    {
        // Arrange
        var (service, db, conn) = CreateService();
        using var _ = conn;

        var socio = new Person
        {
            NomeCompleto = "Overdue Member",
            Status = PersonStatus.Socio,
            DataAdesao = DateTime.Today.AddYears(-1),
            TipoQuota = TipoQuota.Semestral,
            DataVencimentoQuotas = DateTime.Today.AddDays(-10),
            ValorQuotas = 3500
        };
        db.Persons.Add(socio);
        await db.SaveChangesAsync();

        // Act - Automatic demotion (0 days grace period)
        var demoted = await service.AutoDemoteOverdueMembersAsync(gracePeriodDays: 0);

        // Assert
        Assert.Single(demoted);
        Assert.Equal(socio.ID, demoted[0].ID);
        Assert.Equal(PersonStatus.Inactive, demoted[0].Status);
    }
}
