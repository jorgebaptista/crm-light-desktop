using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.ViewModels;

public class BalancoViewModelTests
{
    [Fact]
    public async Task LoadBalancoAsync_WithNoData_ReturnsEmptyList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var balancoService = new BalancoService(db);
        var viewModel = new BalancoViewModel(balancoService);

        // Act
        await viewModel.LoadBalancoAsync(2025);

        // Assert
        Assert.Empty(viewModel.BalancoItems);
        Assert.Equal(0, viewModel.TotalReceitas);
        Assert.Equal(0, viewModel.TotalDespesas);
        Assert.Equal(0, viewModel.SaldoTotal);
    }

    [Fact]
    public async Task LoadBalancoAsync_WithData_CalculatesCorrectTotals()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socio = new Socio { NomeCompleto = "Member 1" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        db.Receipts.Add(new Receipt
        {
            SocioId = socio.ID,
            Number = "2025-0001",
            IssueDate = new DateTime(2025, 1, 5),
            AmountCents = 2500,
            Place = "HQ",
            FilePath = "r.pdf"
        });

        var evento = new Evento
        {
            NomeEvento = "Sprint",
            TipoEvento = "Corrida",
            DataEvento = new DateTime(2025, 3, 15)
        };
        db.Eventos.Add(evento);
        await db.SaveChangesAsync();

        db.EventoLancamentos.Add(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Patrocínio",
            Receita = 5000,
            Despesa = 0,
            DataLancamento = new DateTime(2025, 3, 16)
        });
        db.EventoLancamentos.Add(new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Logística",
            Receita = 0,
            Despesa = 2000,
            DataLancamento = new DateTime(2025, 3, 17)
        });

        var item = new EquipmentItem { Name = "Camisola", InitialStock = 5 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        db.EquipmentSales.Add(new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 1,
            UnitPriceCents = 3000,
            When = new DateTime(2025, 4, 1),
            SocioId = socio.ID
        });

        await db.SaveChangesAsync();

        var balancoService = new BalancoService(db);
        var viewModel = new BalancoViewModel(balancoService);

        // Act
        await viewModel.LoadBalancoAsync(2025);

        // Assert
        var expectedReceitas = 2500 + 5000 + 3000;
        var expectedDespesas = 2000;
        Assert.Equal(expectedReceitas, viewModel.TotalReceitas);
        Assert.Equal(expectedDespesas, viewModel.TotalDespesas);
        Assert.Equal(expectedReceitas - expectedDespesas, viewModel.SaldoTotal);
    }

    [Fact]
    public async Task PropertyChanged_WhenBalancoItemsUpdated_RaisesMultipleEvents()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var balancoService = new BalancoService(db);
        var viewModel = new BalancoViewModel(balancoService);

        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (sender, e) => changedProperties.Add(e.PropertyName);

        // Act
        await viewModel.LoadBalancoAsync(2025);

        // Assert
        Assert.Contains("BalancoItems", changedProperties);
        Assert.Contains("TotalReceitas", changedProperties);
        Assert.Contains("TotalDespesas", changedProperties);
        Assert.Contains("SaldoTotal", changedProperties);
    }

    [Fact]
    public async Task TotalReceitas_SumsAllReceitasFromBalancoItems()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socio = new Socio { NomeCompleto = "Member" };
        db.Socios.Add(socio);
        await db.SaveChangesAsync();

        db.Receipts.AddRange(
            new Receipt { SocioId = socio.ID, Number = "2025-0001", IssueDate = new DateTime(2025, 1, 10), AmountCents = 4000, Place = "HQ", FilePath = "a.pdf" },
            new Receipt { SocioId = socio.ID, Number = "2025-0002", IssueDate = new DateTime(2025, 2, 5), AmountCents = 3500, Place = "HQ", FilePath = "b.pdf" }
        );
        await db.SaveChangesAsync();

        var balancoService = new BalancoService(db);
        var viewModel = new BalancoViewModel(balancoService);

        // Act
        await viewModel.LoadBalancoAsync(2025);

        // Assert
        Assert.Equal(7500, viewModel.TotalReceitas);
    }

    [Fact]
    public async Task SaldoTotal_IsReceitasMinusDespesas()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var balancoService = new BalancoService(db);
        var viewModel = new BalancoViewModel(balancoService);

        await viewModel.LoadBalancoAsync(2025);

        // Act & Assert
        var expectedSaldo = viewModel.TotalReceitas - viewModel.TotalDespesas;
        Assert.Equal(expectedSaldo, viewModel.SaldoTotal);
    }
}
