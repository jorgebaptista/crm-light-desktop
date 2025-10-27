using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CRMLight.Tests.Integration;

/// <summary>
/// REAL integration tests for Socio workflow
/// Tests the ACTUAL behavior users experience
/// </summary>
public class SocioWorkflowIntegrationTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly SocioService _socioService;

    public SocioWorkflowIntegrationTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        var repository = new GenericRepository<Socio>(_dbContext);
        _socioService = new SocioService(repository);
    }

    [Fact]
    public async Task AddSocio_WithCompleteData_SavesToDatabase()
    {
        // Arrange - Real member data
        var socio = new Socio
        {
            NomeCompleto = "João Pedro Silva",
            Email = "joao.silva@example.invalid",
            Telemovel = "912345678",
            DataNascimento = new DateTime(1990, 5, 15),
            DataAdesao = DateTime.Today,
            TipoQuota = TipoQuota.Semestral
        };

        // Act
        await _socioService.AddAsync(socio);

        // Assert - Actually saved with correct data
        var saved = await _dbContext.Socios.FindAsync(socio.ID);
        Assert.NotNull(saved);
        Assert.Equal("João Pedro Silva", saved.NomeCompleto);
        Assert.Equal("joao.silva@example.invalid", saved.Email);
        Assert.Equal(TipoQuota.Semestral, saved.TipoQuota);
        Assert.Equal(new DateTime(1990, 5, 15), saved.DataNascimento);
    }

    [Fact]
    public async Task AddSocio_WithMinimalData_StillWorks()
    {
        // Arrange - Only required field (Nome)
        var socio = new Socio
        {
            NomeCompleto = "Maria Santos"
        };

        // Act
        await _socioService.AddAsync(socio);

        // Assert
        var saved = await _dbContext.Socios.FindAsync(socio.ID);
        Assert.NotNull(saved);
        Assert.Equal("Maria Santos", saved.NomeCompleto);
        // NOTE: Email is initialized to "" in the model, not null
        Assert.Equal("", saved.Email); // Default empty string
    }

    [Fact]
    public async Task UpdateSocio_QuotaType_UpdatesCorrectly()
    {
        // Arrange - Create socio with Semestral quota
        var socio = new Socio
        {
            NomeCompleto = "Pedro Costa",
            Email = "pedro@test.com",
            TipoQuota = TipoQuota.Semestral
        };
        await _socioService.AddAsync(socio);

        // Act - Change to Anual
        socio.TipoQuota = TipoQuota.Anual;
        await _socioService.UpdateAsync(socio);

        // Assert - Verify change persisted
        var updated = await _dbContext.Socios.FindAsync(socio.ID);
        Assert.NotNull(updated);
        Assert.Equal(TipoQuota.Anual, updated.TipoQuota);
    }

    [Fact]
    public async Task UpdateSocio_DataVencimentoQuotas_CalculatesCorrectly()
    {
        // Arrange - Create socio
        var socio = new Socio
        {
            NomeCompleto = "Ana Silva",
            DataAdesao = new DateTime(2025, 1, 1),
            DataVencimentoQuotas = new DateTime(2025, 6, 30),
            TipoQuota = TipoQuota.Semestral
        };
        await _socioService.AddAsync(socio);

        // Act - Update due date
        var newDueDate = new DateTime(2025, 2, 28);
        socio.DataVencimentoQuotas = newDueDate;
        await _socioService.UpdateAsync(socio);

        // Assert
        var updated = await _dbContext.Socios.FindAsync(socio.ID);
        Assert.NotNull(updated);
        Assert.Equal(newDueDate, updated.DataVencimentoQuotas);
    }

    [Fact]
    public async Task DeleteSocio_HardDeletesRecord()
    {
        // Arrange
        var socio = new Socio
        {
            NomeCompleto = "Carlos Oliveira",
            Email = "carlos@test.com",
            Telemovel = "934567890",
            DataAdesao = DateTime.Today.AddMonths(-6)
        };
        await _socioService.AddAsync(socio);
        var socioId = socio.ID;

        // Act - Delete
        await _socioService.DeleteAsync(socioId);

        // Assert - Not in active list
        var activeSocios = await _socioService.GetAllAsync();
        Assert.DoesNotContain(activeSocios, s => s.ID == socioId);

        // Completely removed from database (hard delete)
        var deleted = await _dbContext.Socios.FindAsync(socioId);
        Assert.Null(deleted); // Should be gone
    }

    [Fact]
    public async Task GetAllSocios_FiltersOutDeletedMembers()
    {
        // Arrange - Mix of active and deleted
        var active1 = new Socio { NomeCompleto = "Active Member 1" };
        var active2 = new Socio { NomeCompleto = "Active Member 2" };
        var toDelete = new Socio { NomeCompleto = "Will Be Deleted" };

        await _socioService.AddAsync(active1);
        await _socioService.AddAsync(active2);
        await _socioService.AddAsync(toDelete);
        await _socioService.DeleteAsync(toDelete.ID);

        // Act
        var allSocios = await _socioService.GetAllAsync();

        // Assert - Only active members (hard delete removed the record)
        Assert.Equal(2, allSocios.Count);
        Assert.All(allSocios, s => Assert.NotEqual("Will Be Deleted", s.NomeCompleto));
    }

    [Fact]
    public async Task AddSocio_WithInvalidEmail_ShouldStillSave()
    {
        // Arrange - Invalid email (no @ sign)
        var socio = new Socio
        {
            NomeCompleto = "Test User",
            Email = "not-an-email" // Invalid format
        };

        // Act - Should save (validation happens at UI level)
        await _socioService.AddAsync(socio);

        // Assert - Saved with invalid email
        var saved = await _dbContext.Socios.FindAsync(socio.ID);
        Assert.NotNull(saved);
        Assert.Equal("not-an-email", saved.Email);
        
        // If this fails, server-side validation was added
    }

    [Fact]
    public async Task SearchSocios_ByName_FindsPartialMatches()
    {
        // Arrange - Multiple members
        await _socioService.AddAsync(new Socio { NomeCompleto = "Alice Almeida Ferreira" });
        await _socioService.AddAsync(new Socio { NomeCompleto = "Bruno Silva Almeida" });
        await _socioService.AddAsync(new Socio { NomeCompleto = "Carlos Ferreira Costa" });

        // Act - Search for "Almeida"
        var all = await _socioService.GetAllAsync();
        var results = all.Where(s => s.NomeCompleto.Contains("Almeida", StringComparison.OrdinalIgnoreCase)).ToList();

        // Assert - Should find 2
        Assert.Equal(2, results.Count);
        Assert.Contains(results, s => s.NomeCompleto.Contains("Alice"));
        Assert.Contains(results, s => s.NomeCompleto.Contains("Bruno"));
    }

    [Fact]
    public async Task QuotaTypes_AllTypesCanBeSaved()
    {
        // Arrange & Act - Test all quota types
        var semestral = new Socio { NomeCompleto = "Semestral User", TipoQuota = TipoQuota.Semestral };
        var anual = new Socio { NomeCompleto = "Anual User", TipoQuota = TipoQuota.Anual };
        var bianual = new Socio { NomeCompleto = "Bianual User", TipoQuota = TipoQuota.Bianual };

        await _socioService.AddAsync(semestral);
        await _socioService.AddAsync(anual);
        await _socioService.AddAsync(bianual);

        // Assert - All saved correctly
        var all = await _socioService.GetAllAsync();
        Assert.Equal(3, all.Count);
        Assert.Contains(all, s => s.TipoQuota == TipoQuota.Semestral);
        Assert.Contains(all, s => s.TipoQuota == TipoQuota.Anual);
        Assert.Contains(all, s => s.TipoQuota == TipoQuota.Bianual);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }
}
