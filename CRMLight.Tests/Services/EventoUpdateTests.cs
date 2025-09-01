using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class EventoUpdateTests
{
    [Fact]
    public async Task UpdateEventoAsync_WithChanges_UpdatesSuccessfully()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Evento>(db);

        // Create an event
        var originalEvento = new Evento
        {
            TipoEvento = "Corrida de Montanha",
            DataEvento = DateTime.Today,
            PrecoSocio = 500, // €5.00 in cents
            PrecoCliente = 1000 // €10.00 in cents
        };
        var created = await repo.CreateAsync(originalEvento);

        // Create a modified version
        var updatedEvento = new Evento
        {
            ID = created.ID,
            TipoEvento = "Trail Running",
            DataEvento = DateTime.Today,
            PrecoSocio = 600, // €6.00 in cents
            PrecoCliente = 1000 // €10.00 in cents
        };

        // Update should detect changes
        var (resultEvento, wasUpdated) = await repo.UpdateAsync(updatedEvento);

        // Verify the update worked
        Assert.True(wasUpdated, "Expected the event to be updated");
        Assert.Equal("Trail Running", resultEvento.TipoEvento);
        Assert.Equal(600, resultEvento.PrecoSocio);

        // Verify in database
        var fromDb = await repo.GetByIdAsync(created.ID);
        Assert.NotNull(fromDb);
        Assert.Equal("Trail Running", fromDb!.TipoEvento);
        Assert.Equal(600, fromDb.PrecoSocio);
    }

    [Fact]
    public async Task UpdateEventoAsync_WithNoChanges_ReturnsNotUpdated()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var repo = new GenericRepository<Evento>(db);

        // Create an event
        var originalEvento = new Evento
        {
            TipoEvento = "Corrida de Montanha",
            DataEvento = DateTime.Today,
            PrecoSocio = 500, // €5.00 in cents
            PrecoCliente = 1000 // €10.00 in cents
        };
        var created = await repo.CreateAsync(originalEvento);

        // Create an identical "copy" (no changes)
        var unchangedEvento = new Evento
        {
            ID = created.ID,
            TipoEvento = "Corrida de Montanha",
            DataEvento = DateTime.Today,
            PrecoSocio = 500,
            PrecoCliente = 1000
        };

        // Update with no changes
        var (resultEvento, wasUpdated) = await repo.UpdateAsync(unchangedEvento);

        // Verify no update occurred
        Assert.False(wasUpdated, "Expected no update when no changes are detected");
        Assert.Equal("Corrida de Montanha", resultEvento.TipoEvento);
        Assert.Equal(500, resultEvento.PrecoSocio);
        Assert.Equal(1000, resultEvento.PrecoCliente);
    }
}