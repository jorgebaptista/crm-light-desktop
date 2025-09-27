using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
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

        var socioRepo = new GenericRepository<Socio>(db);
        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db);

        // Add test data: socios with quotas and events with lancamentos
        var socio1 = new Socio
        {
            NomeCompleto = "Member 1",
            ValorQuotas = 2500, // €25
            DataAdesao = new DateTime(2025, 1, 15),
            DataVencimentoQuotas = new DateTime(2025, 6, 1)
        };
        var socio2 = new Socio
        {
            NomeCompleto = "Member 2",
            ValorQuotas = 3000, // €30
            DataAdesao = new DateTime(2025, 2, 10),
            DataVencimentoQuotas = new DateTime(2025, 12, 1)
        };

        db.Socios.Add(socio1);
        db.Socios.Add(socio2);
        await db.SaveChangesAsync();

        var evento = new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = new DateTime(2025, 3, 15),
            PrecoSocio = 1000,
            PrecoCliente = 1500
        };
        await eventoService.AddEventoAsync(evento);

        var lancamento = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Test Income",
            Receita = 5000, // €50
            Despesa = 2000, // €20
            DataLancamento = new DateTime(2025, 3, 15)
        };
        await eventoService.AddLancamentoAsync(lancamento);

        var balancoService = new BalancoService(db);
        var viewModel = new BalancoViewModel(balancoService);

        // Act
        await viewModel.LoadBalancoAsync(2025);

        // Assert
        Assert.NotEmpty(viewModel.BalancoItems);
        Assert.True(viewModel.TotalReceitas > 0);
        Assert.True(viewModel.TotalDespesas >= 0);
        Assert.Equal(viewModel.TotalReceitas - viewModel.TotalDespesas, viewModel.SaldoTotal);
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

        // Add multiple socios with quotas
        var socio1 = new Socio
        {
            NomeCompleto = "Member 1",
            ValorQuotas = 5000,
            DataAdesao = new DateTime(2025, 1, 15),
            DataVencimentoQuotas = new DateTime(2025, 6, 1)
        };
        var socio2 = new Socio
        {
            NomeCompleto = "Member 2",
            ValorQuotas = 3000,
            DataAdesao = new DateTime(2025, 3, 20),
            DataVencimentoQuotas = new DateTime(2025, 12, 1)
        };

        db.Socios.Add(socio1);
        db.Socios.Add(socio2);
        await db.SaveChangesAsync();

        var balancoService = new BalancoService(db);
        var viewModel = new BalancoViewModel(balancoService);

        // Act
        await viewModel.LoadBalancoAsync(2025);

        // Assert - at least quota values should be in receitas
        Assert.True(viewModel.TotalReceitas >= 8000); // At least €80 from quotas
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
