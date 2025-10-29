using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace CRMLight.Tests.ViewModels;

/// <summary>
/// Tests for PersonsViewModel - the unified ViewModel that replaced SociosViewModel and ClientesViewModel.
/// Tests filtering by Status (Socio/Cliente), birthday filtering, and CRUD operations.
/// </summary>
public class PersonsViewModelTests
{
    [Fact]
    public async Task LoadActiveMembersAsync_FiltersPersonsWithStatusSocio()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var socio1 = new Person { NomeCompleto = "Socio One", Status = PersonStatus.Socio };
        var socio2 = new Person { NomeCompleto = "Socio Two", Status = PersonStatus.Socio };
        var cliente = new Person { NomeCompleto = "Cliente One", Status = PersonStatus.Cliente };
        var inactive = new Person { NomeCompleto = "Inactive One", Status = PersonStatus.Inactive };

        await personService.AddPersonAsync(socio1);
        await personService.AddPersonAsync(socio2);
        await personService.AddPersonAsync(cliente);
        await personService.AddPersonAsync(inactive);

        // Act
        await viewModel.LoadActiveMembersAsync();

        // Assert - should only load Socios
        Assert.Equal(2, viewModel.PersonsFiltered.Count);
        Assert.All(viewModel.PersonsFiltered, p => Assert.Equal(PersonStatus.Socio, p.Status));
        Assert.Contains(viewModel.PersonsFiltered, p => p.NomeCompleto == "Socio One");
        Assert.Contains(viewModel.PersonsFiltered, p => p.NomeCompleto == "Socio Two");
    }

    [Fact]
    public async Task LoadClientesAsync_FiltersPersonsWithStatusCliente()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var socio = new Person { NomeCompleto = "Socio One", Status = PersonStatus.Socio };
        var cliente1 = new Person { NomeCompleto = "Cliente One", Status = PersonStatus.Cliente };
        var cliente2 = new Person { NomeCompleto = "Cliente Two", Status = PersonStatus.Cliente };
        var inactive = new Person { NomeCompleto = "Inactive One", Status = PersonStatus.Inactive };

        await personService.AddPersonAsync(socio);
        await personService.AddPersonAsync(cliente1);
        await personService.AddPersonAsync(cliente2);
        await personService.AddPersonAsync(inactive);

        // Act
        await viewModel.LoadClientesAsync();

        // Assert - should only load Clientes
        Assert.Equal(2, viewModel.PersonsFiltered.Count);
        Assert.All(viewModel.PersonsFiltered, p => Assert.Equal(PersonStatus.Cliente, p.Status));
        Assert.Contains(viewModel.PersonsFiltered, p => p.NomeCompleto == "Cliente One");
        Assert.Contains(viewModel.PersonsFiltered, p => p.NomeCompleto == "Cliente Two");
    }

    [Fact]
    public async Task AddPersonAsync_AddsPerson()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var person = new Person
        {
            NomeCompleto = "New Person",
            Email = "new@example.com",
            Status = PersonStatus.Socio
        };

        // Act
        await viewModel.AddPersonAsync(person);
        await viewModel.LoadActiveMembersAsync();

        // Assert
        Assert.Single(viewModel.PersonsFiltered);
        Assert.Equal("New Person", viewModel.PersonsFiltered[0].NomeCompleto);
        Assert.Equal(PersonStatus.Socio, viewModel.PersonsFiltered[0].Status);
    }

    [Fact]
    public async Task UpdatePersonAsync_UpdatesAndReloadsCorrectList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var person = new Person
        {
            NomeCompleto = "Original Name",
            Email = "test@example.com",
            Status = PersonStatus.Socio
        };
        await personService.AddPersonAsync(person);
        await viewModel.LoadActiveMembersAsync();

        // Act
        person.NomeCompleto = "Updated Name";
        var (updated, wasUpdated) = await viewModel.UpdatePersonAsync(person);

        // Assert
        Assert.True(wasUpdated);
        Assert.Equal("Updated Name", updated.NomeCompleto);
        Assert.Single(viewModel.PersonsFiltered);
        Assert.Equal("Updated Name", viewModel.PersonsFiltered[0].NomeCompleto);
    }

    [Fact]
    public async Task DeletePersonAsync_RemovesPerson()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var person = new Person
        {
            NomeCompleto = "To Delete",
            Status = PersonStatus.Socio
        };
        await personService.AddPersonAsync(person);
        await viewModel.LoadActiveMembersAsync();
        Assert.Single(viewModel.PersonsFiltered);

        // Act
        await viewModel.DeletePersonAsync(person.ID);

        // Assert
        Assert.Empty(viewModel.PersonsFiltered);
    }

    [Fact]
    public async Task PromoteToSocioAsync_UpdatesStatusAndReloadsActiveMembersList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var cliente = new Person
        {
            NomeCompleto = "Cliente to Promote",
            Status = PersonStatus.Cliente
        };
        await personService.AddPersonAsync(cliente);
        await viewModel.LoadActiveMembersAsync(); // Should be empty (no Socios)
        Assert.Empty(viewModel.PersonsFiltered);

        // Act
        var promoted = await viewModel.PromoteToSocioAsync(
            cliente.ID,
            DateTime.Today,
            TipoQuota.Anual,
            null);

        // Assert
        Assert.Equal(PersonStatus.Socio, promoted.Status);
        Assert.Equal(TipoQuota.Anual, promoted.TipoQuota);
        Assert.NotNull(promoted.DataVencimentoQuotas);

        // Should now appear in active members list
        Assert.Single(viewModel.PersonsFiltered);
        Assert.Equal("Cliente to Promote", viewModel.PersonsFiltered[0].NomeCompleto);
        Assert.Equal(PersonStatus.Socio, viewModel.PersonsFiltered[0].Status);
    }

    [Fact]
    public async Task DemoteToClienteAsync_UpdatesStatusAndRemovesFromActiveMembersList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var socio = new Person
        {
            NomeCompleto = "Socio to Demote",
            Status = PersonStatus.Socio,
            TipoQuota = TipoQuota.Anual,
            DataVencimentoQuotas = DateTime.Today.AddMonths(6)
        };
        await personService.AddPersonAsync(socio);
        await viewModel.LoadActiveMembersAsync();
        Assert.Single(viewModel.PersonsFiltered);

        // Act
        var demoted = await viewModel.DemoteToClienteAsync(socio.ID, "Test demotion");

        // Assert
        Assert.Equal(PersonStatus.Cliente, demoted.Status);
        Assert.Null(demoted.TipoQuota);
        Assert.Null(demoted.DataVencimentoQuotas);

        // Should no longer appear in active members list
        Assert.Empty(viewModel.PersonsFiltered);
    }

    [Fact]
    public async Task ApplyFilter_ShowBirthdaysFalse_ShowsAllPersons()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var person1 = new Person
        {
            NomeCompleto = "Person One",
            Status = PersonStatus.Socio,
            DataNascimento = DateTime.Today.AddDays(-1)
        };
        var person2 = new Person
        {
            NomeCompleto = "Person Two",
            Status = PersonStatus.Socio,
            DataNascimento = DateTime.Today.AddDays(-100)
        };

        await personService.AddPersonAsync(person1);
        await personService.AddPersonAsync(person2);
        await viewModel.LoadActiveMembersAsync();

        // Act
        viewModel.ShowBirthdaysThisWeek = false;
        viewModel.ApplyFilter();

        // Assert
        Assert.Equal(2, viewModel.PersonsFiltered.Count);
    }

    [Fact]
    public async Task ApplyFilter_ShowBirthdaysTrue_FiltersCurrentWeekBirthdays()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var today = new DateTime(2025, 10, 7); // Tuesday

        var birthdayThisWeek = new Person
        {
            NomeCompleto = "Birthday This Week",
            Status = PersonStatus.Socio,
            DataNascimento = new DateTime(1990, 10, 8) // Wednesday
        };
        var birthdayDifferentWeek = new Person
        {
            NomeCompleto = "Birthday Different Week",
            Status = PersonStatus.Socio,
            DataNascimento = new DateTime(1990, 10, 20)
        };

        await personService.AddPersonAsync(birthdayThisWeek);
        await personService.AddPersonAsync(birthdayDifferentWeek);

        var originalTodayProvider = PersonsViewModel.TodayProvider;
        try
        {
            PersonsViewModel.TodayProvider = () => today;
            await viewModel.LoadActiveMembersAsync();

            // Act
            viewModel.ShowBirthdaysThisWeek = true;
            viewModel.ApplyFilter();

            // Assert
            Assert.Single(viewModel.PersonsFiltered);
            Assert.Equal("Birthday This Week", viewModel.PersonsFiltered[0].NomeCompleto);
        }
        finally
        {
            PersonsViewModel.TodayProvider = originalTodayProvider;
        }
    }

    [Fact]
    public async Task PropertyChanged_WhenPersonsUpdated_RaisesEvent()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (sender, e) => changedProperties.Add(e.PropertyName);

        // Act
        await viewModel.LoadActiveMembersAsync();

        // Assert
        Assert.Contains("AllPersons", changedProperties);
        Assert.Contains("PersonsFiltered", changedProperties);
    }

    [Fact]
    public void ShowBirthdaysThisWeek_WhenChanged_RaisesPropertyChangedAndAppliesFilter()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        using var _ = conn;

        var personRepo = new GenericRepository<Person>(db);
        var personService = new PersonService(personRepo, db, NullLogger<PersonService>.Instance);
        var viewModel = new PersonsViewModel(personService);

        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (sender, e) => changedProperties.Add(e.PropertyName);

        // Act
        viewModel.ShowBirthdaysThisWeek = true;

        // Assert
        Assert.Contains("ShowBirthdaysThisWeek", changedProperties);
        Assert.True(viewModel.ShowBirthdaysThisWeek);
    }
}
