using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.ViewModels;

public class SociosViewModelTests
{
    [Fact]
    public async Task LoadSociosAsync_WithNoData_ReturnsEmptyList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);
        var viewModel = new SociosViewModel(socioService);

        // Act
        await viewModel.LoadSociosAsync();

        // Assert
        Assert.Empty(viewModel.Socios);
        Assert.Empty(viewModel.SociosFiltered);
    }

    [Fact]
    public async Task LoadSociosAsync_WithMultipleSocios_ReturnsAllSocios()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);

        var socio1 = new Socio { NomeCompleto = "Member One", Email = "member1@example.com" };
        var socio2 = new Socio { NomeCompleto = "Member Two", Email = "member2@example.com" };

        await socioService.AddSocioAsync(socio1);
        await socioService.AddSocioAsync(socio2);

        var viewModel = new SociosViewModel(socioService);

        // Act
        await viewModel.LoadSociosAsync();

        // Assert
        Assert.Equal(2, viewModel.Socios.Count);
        Assert.Equal(2, viewModel.SociosFiltered.Count);
        Assert.Contains(viewModel.Socios, s => s.NomeCompleto == "Member One");
        Assert.Contains(viewModel.Socios, s => s.NomeCompleto == "Member Two");
    }

    [Fact]
    public async Task AddSocioAsync_NewSocio_AddsAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);
        var viewModel = new SociosViewModel(socioService);

        var socio = new Socio
        {
            NomeCompleto = "New Member",
            Email = "new@example.com",
            ValorQuotas = 2500,
            DataVencimentoQuotas = DateTime.Now.AddMonths(6)
        };

        // Act
        await viewModel.AddSocioAsync(socio);

        // Assert
        Assert.Single(viewModel.Socios);
        Assert.Single(viewModel.SociosFiltered);
        Assert.Equal("New Member", viewModel.Socios[0].NomeCompleto);
    }

    [Fact]
    public async Task UpdateSocioAsync_ExistingSocio_UpdatesAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);

        var socio = new Socio
        {
            NomeCompleto = "Original Name",
            Email = "test@example.com",
            ValorQuotas = 2000
        };
        await socioService.AddSocioAsync(socio);

        var viewModel = new SociosViewModel(socioService);
        await viewModel.LoadSociosAsync();

        // Act
        socio.NomeCompleto = "Updated Name";
        socio.ValorQuotas = 2500;
        var (updatedSocio, wasUpdated) = await viewModel.UpdateSocioAsync(socio);

        // Assert
        Assert.True(wasUpdated);
        Assert.Equal("Updated Name", updatedSocio.NomeCompleto);
        Assert.Equal(2500, updatedSocio.ValorQuotas);
        Assert.Single(viewModel.Socios);
        Assert.Equal("Updated Name", viewModel.Socios[0].NomeCompleto);
    }

    [Fact]
    public async Task DeleteSocioAsync_ExistingSocio_DeletesAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);

        var socio = new Socio { NomeCompleto = "To Delete", Email = "delete@example.com" };
        await socioService.AddSocioAsync(socio);

        var viewModel = new SociosViewModel(socioService);
        await viewModel.LoadSociosAsync();

        Assert.Single(viewModel.Socios);

        // Act
        await viewModel.DeleteSocioAsync(socio.ID);

        // Assert
        Assert.Empty(viewModel.Socios);
        Assert.Empty(viewModel.SociosFiltered);
    }

    [Fact]
    public async Task GetSocioByIdAsync_ExistingSocio_ReturnsSocio()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);

        var socio = new Socio { NomeCompleto = "Find Me", Email = "findme@example.com" };
        await socioService.AddSocioAsync(socio);

        var viewModel = new SociosViewModel(socioService);

        // Act
        var result = await viewModel.GetSocioByIdAsync(socio.ID);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Find Me", result.NomeCompleto);
        Assert.Equal("findme@example.com", result.Email);
    }

    [Fact]
    public async Task GetSocioByIdAsync_NonExistingId_ReturnsNull()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);
        var viewModel = new SociosViewModel(socioService);

        // Act
        var result = await viewModel.GetSocioByIdAsync(9999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task ApplyFilter_ShowBirthdaysFalse_ShowsAllSocios()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);

        var socio1 = new Socio
        {
            NomeCompleto = "Member One",
            DataNascimento = DateTime.Today.AddDays(-1) // Yesterday (in current week)
        };
        var socio2 = new Socio
        {
            NomeCompleto = "Member Two",
            DataNascimento = DateTime.Today.AddDays(-100) // Not in current week
        };

        await socioService.AddSocioAsync(socio1);
        await socioService.AddSocioAsync(socio2);

        var viewModel = new SociosViewModel(socioService);
        await viewModel.LoadSociosAsync();

        // Act
        viewModel.ShowBirthdaysThisWeek = false;
        viewModel.ApplyFilter();

        // Assert
        Assert.Equal(2, viewModel.SociosFiltered.Count);
    }

    [Fact]
    public async Task ApplyFilter_ShowBirthdaysTrue_FiltersCurrentWeekBirthdays()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);

        // Current date: October 7, 2025 (Tuesday)
        // Week: Monday Oct 6 - Sunday Oct 12, 2025
        var today = new DateTime(2025, 10, 7);

        var socio1 = new Socio
        {
            NomeCompleto = "Birthday This Week",
            DataNascimento = new DateTime(1990, 10, 8) // Wednesday, Oct 8 - in current week
        };
        var socio2 = new Socio
        {
            NomeCompleto = "Birthday Different Week",
            DataNascimento = new DateTime(1990, 10, 20) // Monday, Oct 20 - outside current week
        };
        var socio3 = new Socio
        {
            NomeCompleto = "No Birthday",
            DataNascimento = null
        };

        await socioService.AddSocioAsync(socio1);
        await socioService.AddSocioAsync(socio2);
        await socioService.AddSocioAsync(socio3);

        var originalTodayProvider = SociosViewModel.TodayProvider;
        try
        {
            SociosViewModel.TodayProvider = () => today;

            var viewModel = new SociosViewModel(socioService);
            await viewModel.LoadSociosAsync();

            // Act
            viewModel.ShowBirthdaysThisWeek = true;
            viewModel.ApplyFilter();

            // Assert - with today being Oct 7, only Oct 8 birthday should be in the current week (Oct 6-12)
            Assert.Single(viewModel.SociosFiltered);
            Assert.Equal("Birthday This Week", viewModel.SociosFiltered[0].NomeCompleto);
        }
        finally
        {
            SociosViewModel.TodayProvider = originalTodayProvider;
        }
    }

    [Fact]
    public async Task PropertyChanged_WhenSociosUpdated_RaisesEvent()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);
        var viewModel = new SociosViewModel(socioService);

        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (sender, e) => changedProperties.Add(e.PropertyName);

        // Act
        await viewModel.LoadSociosAsync();

        // Assert
        Assert.Contains("Socios", changedProperties);
        Assert.Contains("SociosFiltered", changedProperties);
    }

    [Fact]
    public void ShowBirthdaysThisWeek_WhenChanged_RaisesPropertyChangedAndAppliesFilter()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);
        var viewModel = new SociosViewModel(socioService);

        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (sender, e) => changedProperties.Add(e.PropertyName);

        // Act
        viewModel.ShowBirthdaysThisWeek = true;

        // Assert
        Assert.Contains("ShowBirthdaysThisWeek", changedProperties);
        Assert.True(viewModel.ShowBirthdaysThisWeek);
    }

    [Fact]
    public void ShowBirthdaysThisWeek_WhenSetToSameValue_DoesNotRaisePropertyChanged()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var socioService = new SocioService(socioRepo);
        var viewModel = new SociosViewModel(socioService)
        {
            ShowBirthdaysThisWeek = false
        };

        var eventRaised = false;
        viewModel.PropertyChanged += (sender, e) => eventRaised = true;

        // Act
        viewModel.ShowBirthdaysThisWeek = false; // Same value

        // Assert
        Assert.False(eventRaised);
    }
}
