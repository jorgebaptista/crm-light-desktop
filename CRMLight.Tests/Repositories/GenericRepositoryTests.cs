using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Repositories;

public class GenericRepositoryTests
{
    [Fact]
    public async Task CreateAsync_SavesEntityWithId()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Person>(db);
        var person = new Person { NomeCompleto = "Test", Status = PersonStatus.Socio };

        var result = await repository.CreateAsync(person);

        Assert.NotEqual(0, result.ID);
        Assert.Equal("Test", result.NomeCompleto);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectEntity()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Person>(db);
        var person = new Person { NomeCompleto = "Find Me", Status = PersonStatus.Socio };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var result = await repository.GetByIdAsync(person.ID);

        Assert.NotNull(result);
        Assert.Equal("Find Me", result!.NomeCompleto);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllEntities()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Person>(db);
        db.Persons.AddRange([
            new Person { NomeCompleto = "Person 1", Status = PersonStatus.Cliente },
            new Person { NomeCompleto = "Person 2", Status = PersonStatus.Cliente },
            new Person { NomeCompleto = "Person 3", Status = PersonStatus.Cliente }
        ]);
        await db.SaveChangesAsync();

        var result = await repository.GetAllAsync();

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task DeleteAsync_RemovesEntity()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repository = new GenericRepository<Person>(db);
        var person = new Person { NomeCompleto = "Delete Me", Status = PersonStatus.Socio };
        db.Persons.Add(person);
        await db.SaveChangesAsync();

        var deleted = await repository.DeleteAsync(person.ID);

        // Person uses soft delete (ISoftDeletable), so entity should still exist in DB
        // but be marked as deleted
        var check = await db.Persons.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.ID == person.ID);

        Assert.NotNull(deleted);
        Assert.NotNull(check); // Entity should still exist (soft deleted)
        Assert.NotNull(check.DeletedAt); // Should have deletion timestamp
    }
}