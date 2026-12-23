using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Services;
using CRMLight.Services.Env;
using CRMLight.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace CRMLight.Tests.Integration;

public class LocalDemoTests
{
    [Fact]
    public async Task ReopeningDemo_PreservesExistingRecordsWithoutDuplicatingSales()
    {
        var (db, connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var disposableConnection = connection;
        await using var disposableContext = db;
        var transactions = new TransactionService(db);
        var people = new PersonService(new GenericRepository<Person>(db), db, NullLogger<PersonService>.Instance);
        var events = new EventoService(new GenericRepository<Evento>(db), db, transactions, null!, NullLogger<EventoService>.Instance);
        var equipment = new EquipmentService(db, transactions);
        var demo = new DatabaseSeederService(db, people, events, equipment, transactions,
            new ClubProfileSettingsStore(), NullLogger<DatabaseSeederService>.Instance);

        await demo.SeedDatabaseAsync();
        var firstRun = (db.Persons.Count(), db.Eventos.Count(), db.EquipmentSales.Count(), db.Transactions.Count());
        Assert.True(firstRun.Item1 > 0 && firstRun.Item2 > 0 && firstRun.Item3 > 0 && firstRun.Item4 > 0);
        Assert.All(db.Persons, p => Assert.EndsWith("@example.invalid", p.Email));

        await demo.SeedDatabaseAsync();

        Assert.Equal(firstRun, (db.Persons.Count(), db.Eventos.Count(), db.EquipmentSales.Count(), db.Transactions.Count()));
    }
}
