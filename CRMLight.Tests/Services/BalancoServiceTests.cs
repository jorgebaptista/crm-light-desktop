using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class BalancoServiceTests
{
    [Fact]
    public async Task GetBalancoAnualAsync_ComputesTotalsPerYear()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = new BalancoService(db);

        // Create test socios with fees
        var socio1 = new Socio
        {
            NomeCompleto = "Socio 1",
            DataAdesao = new DateTime(2024, 1, 15),
            ValorQuotas = 5000, // 50 euros in cents
            TipoQuota = TipoQuota.Anual
        };
        var socio2 = new Socio
        {
            NomeCompleto = "Socio 2",
            DataAdesao = new DateTime(2024, 3, 20),
            ValorQuotas = 3000, // 30 euros in cents
            TipoQuota = TipoQuota.Semestral
        };

        db.Socios.AddRange(socio1, socio2);

        // Create test events
        var evento1 = new Evento
        {
            TipoEvento = "Passeio",
            DataEvento = new DateTime(2024, 6, 1),
            PrecoSocio = 1000, // 10 euros
            PrecoCliente = 1500 // 15 euros
        };
        var evento2 = new Evento
        {
            TipoEvento = "Workshop",
            DataEvento = new DateTime(2024, 8, 15),
            PrecoSocio = 2000, // 20 euros
            PrecoCliente = 2500 // 25 euros
        };

        db.Eventos.AddRange(evento1, evento2);
        await db.SaveChangesAsync();

        // Add some participants
        db.EventoSocios.AddRange(
            new EventoSocio { EventoId = evento1.ID, SocioId = socio1.ID },
            new EventoSocio { EventoId = evento2.ID, SocioId = socio2.ID }
        );
        await db.SaveChangesAsync();

        var result = await service.GetBalancoAnualAsync(2024);

        Assert.NotEmpty(result);

        // Check that we have fee entries for both socios
        var feeEntries = result.Where(r => r.TipoEvento.StartsWith("Quota")).ToList();
        Assert.Equal(2, feeEntries.Count);

        // Check that we have event entries
        var eventEntries = result.Where(r => !r.TipoEvento.StartsWith("Quota")).ToList();
        Assert.Equal(2, eventEntries.Count);

        // Verify total calculations
        var totalReceitas = result.Sum(r => r.Receitas);
        var expectedSocioFees = 5000 + 3000; // 50 + 30 euros in cents
        var expectedEventRevenue = 1000 + 2000; // Events with 1 participant each

        Assert.Equal(expectedSocioFees + expectedEventRevenue, totalReceitas);
    }

    [Fact]
    public async Task GetBalancoAnualAsync_FiltersCorrectYear()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = new BalancoService(db);

        // Create data for different years
        var socio2023 = new Socio
        {
            NomeCompleto = "Socio 2023",
            DataAdesao = new DateTime(2023, 1, 1),
            ValorQuotas = 5000
        };
        var socio2024 = new Socio
        {
            NomeCompleto = "Socio 2024",
            DataAdesao = new DateTime(2024, 1, 1),
            ValorQuotas = 6000
        };

        db.Socios.AddRange(socio2023, socio2024);
        await db.SaveChangesAsync();

        var result2024 = await service.GetBalancoAnualAsync(2024);
        var result2023 = await service.GetBalancoAnualAsync(2023);

        // 2024 should only have the 2024 socio
        Assert.Single(result2024);
        Assert.Contains(result2024, r => r.TipoEvento.Contains("Socio 2024"));

        // 2023 should only have the 2023 socio
        Assert.Single(result2023);
        Assert.Contains(result2023, r => r.TipoEvento.Contains("Socio 2023"));
    }
}