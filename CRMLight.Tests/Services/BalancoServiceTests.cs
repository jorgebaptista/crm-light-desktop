using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class BalancoServiceTests
{
    [Fact]
    public async Task GetBalancoAnualAsync_IncludesReceiptsEquipmentAndEventData()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = new BalancoService(db);

        var socio = new Socio
        {
            NomeCompleto = "Maria Silva",
            DataAdesao = new DateTime(2023, 5, 1),
            TipoQuota = TipoQuota.Anual
        };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        db.Receipts.Add(new Receipt
        {
            SocioId = socio.ID,
            Number = "2024-0001",
            IssueDate = new DateTime(2024, 2, 10),
            AmountCents = 15000,
            Place = "Sede",
            FilePath = "receipt-2024-0001.pdf"
        });

        var evento = new Evento
        {
            NomeEvento = "Trail Ria Formosa",
            TipoEvento = "Trail",
            DataEvento = new DateTime(2024, 3, 20),
            PrecoSocio = 2000,
            PrecoCliente = 3000
        };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        db.EventoSocios.Add(new EventoSocio { EventoId = evento.ID, SocioId = socio.ID });
        db.EventoLancamentos.Add(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Medalhas",
            Despesa = 8000,
            Receita = 0,
            DataLancamento = new DateTime(2024, 3, 25)
        });

        var item = new EquipmentItem { Name = "Camisola Oficial", InitialStock = 10 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        db.EquipmentSales.Add(new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 2,
            UnitPriceCents = 2500,
            When = new DateTime(2024, 4, 5),
            SocioId = socio.ID
        });

        await db.SaveChangesAsync();

        var result = await service.GetBalancoAnualAsync(2024);

        Assert.Contains(result, r => r.SourceType == BalancoItemSources.Receipt && r.Receitas == 15000);
        var participants = result.Single(r => r.SourceType == BalancoItemSources.EventParticipant);
        Assert.True(participants.IsProjection);
        Assert.Equal(1, participants.ParticipantesSocios);
        Assert.Equal(evento.PrecoSocio, participants.EventoPrecoSocio);
        Assert.Contains(result, r => r.SourceType == BalancoItemSources.EventLancamento && r.Despesas == 8000);
        Assert.Contains(result, r => r.SourceType == BalancoItemSources.EquipmentSale && r.Receitas == 5000);
    }

    [Fact]
    public async Task GetBalancoAnualAsync_FiltersByYear()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = new BalancoService(db);

        var socio = new Socio { NomeCompleto = "Tester" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        db.Receipts.AddRange(
            new Receipt { SocioId = socio.ID, Number = "2023-0001", IssueDate = new DateTime(2023, 12, 20), AmountCents = 5000, Place = "Sede", FilePath = "a.pdf" },
            new Receipt { SocioId = socio.ID, Number = "2024-0001", IssueDate = new DateTime(2024, 1, 10), AmountCents = 7000, Place = "Sede", FilePath = "b.pdf" }
        );
        await db.SaveChangesAsync();

        var result2024 = await service.GetBalancoAnualAsync(2024);
        var result2023 = await service.GetBalancoAnualAsync(2023);

        Assert.Single(result2024);
        Assert.Equal("2024-0001", result2024.Single().ReceiptNumber);

        Assert.Single(result2023);
        Assert.Equal("2023-0001", result2023.Single().ReceiptNumber);
    }

    [Fact]
    public async Task GetBalancoAnualAsync_OrdersByDate()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = new BalancoService(db);

        var socio = new Socio { NomeCompleto = "Ana" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        db.Receipts.Add(new Receipt { SocioId = socio.ID, Number = "2024-0001", IssueDate = new DateTime(2024, 5, 5), AmountCents = 5000, Place = "Sede", FilePath = "rec.pdf" });
        db.EquipmentItems.Add(new EquipmentItem { Name = "Buff", InitialStock = 5 });
        await db.SaveChangesAsync();

        db.EquipmentSales.Add(new EquipmentSale { ItemId = db.EquipmentItems.Single().ID, Quantity = 1, UnitPriceCents = 3000, When = new DateTime(2024, 3, 1) });
        await db.SaveChangesAsync();

        var result = await service.GetBalancoAnualAsync(2024);

        Assert.Equal(BalancoItemSources.EquipmentSale, result.First().SourceType);
        Assert.Equal(BalancoItemSources.Receipt, result.Last().SourceType);
    }
}
