using CRMLight.Models;
using CRMLight.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Services;

public class BalancoServiceTests
{
    [Fact]
    public async Task UpdateBalancoAnualAsync_ComputesTotalsPerYear()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var svc = new BalancoService(db);

        var e2024 = new Evento { TipoEvento = "2024", DataEvento = new DateTime(2024, 5, 1), PrecoSocio = 0, PrecoCliente = 0 };
        var e2025 = new Evento { TipoEvento = "2025", DataEvento = new DateTime(2025, 6, 1), PrecoSocio = 0, PrecoCliente = 0 };
        db.Eventos.AddRange(e2024, e2025);
        await db.SaveChangesAsync();

        db.BalancoEventos.AddRange(
            new BalancoEvento { EventoId = e2024.ID, Entradas = 1000, Despesas = 200 },
            new BalancoEvento { EventoId = e2024.ID, Entradas = 500, Despesas = 100 },
            new BalancoEvento { EventoId = e2025.ID, Entradas = 2000, Despesas = 300 }
        );
        await db.SaveChangesAsync();

        await svc.UpdateBalancoAnualAsync();

        var y2024 = await db.BalancoAnuais.FirstOrDefaultAsync(b => b.Ano == 2024);
        var y2025 = await db.BalancoAnuais.FirstOrDefaultAsync(b => b.Ano == 2025);
        Assert.NotNull(y2024);
        Assert.NotNull(y2025);
        Assert.Equal(1500, y2024!.TotalEntradas);
        Assert.Equal(300, y2024.TotalDespesas);
        Assert.Equal(1200, y2024.SaldoTotal);

        Assert.Equal(2000, y2025!.TotalEntradas);
        Assert.Equal(300, y2025.TotalDespesas);
        Assert.Equal(1700, y2025.SaldoTotal);
    }
}

