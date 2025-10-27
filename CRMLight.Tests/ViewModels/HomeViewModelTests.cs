using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.ViewModels;

public class HomeViewModelTests
{
    [Fact]
    public async Task LoadDashboardDataAsync_WithRealData_CalculatesCorrectStats()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);
        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);

        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);
        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);

        var viewModel = new HomeViewModel(socioService, eventoService);

        // Add test data
        var socio1 = new Socio
        {
            NomeCompleto = "Test Member 1",
            ValorQuotas = 2500, // 25.00
            DataVencimentoQuotas = DateTime.Now.AddDays(10)
        };

        var socio2 = new Socio
        {
            NomeCompleto = "Test Member 2",
            ValorQuotas = 3000, // 30.00
            DataVencimentoQuotas = DateTime.Now.AddDays(-40) // Expired
        };

        await socioService.AddSocioAsync(socio1);
        await socioService.AddSocioAsync(socio2);

        var evento = new Evento
        {
            TipoEvento = "Test Event",
            DataEvento = DateTime.Now, // This month
            PrecoSocio = 1000,
            PrecoCliente = 1500
        };

        await eventoService.AddEventoAsync(evento);

        // Act
        await viewModel.LoadDashboardDataAsync();

        // Assert
        Assert.Equal(2, viewModel.MembrosAtivos);
        Assert.Equal(1, viewModel.EventosEsteMes);
        Assert.Equal(55.00m, viewModel.SaldoAtual); // (2500 + 3000) / 100
        Assert.Equal(25.00m, viewModel.EntradasEsteMes); // Only current member
        Assert.False(viewModel.IsLoading);
    }

    [Fact]
    public async Task LoadDashboardDataAsync_WithNoData_HandlesGracefully()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var socioRepo = new GenericRepository<Socio>(db);
        var clienteRepo = new GenericRepository<Cliente>(db);
        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);

        var socioService = new SocioService(socioRepo);
        var clienteService = new ClienteService(clienteRepo);
        var receiptRepo = new GenericRepository<Receipt>(db);
        var receiptService = new ReceiptService(db, receiptRepo, new TransactionService(db));
        var eventoService = new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db, new TransactionService(db), receiptService);

        var viewModel = new HomeViewModel(socioService, eventoService);

        // Act
        await viewModel.LoadDashboardDataAsync();

        // Assert
        Assert.Equal(0, viewModel.MembrosAtivos);
        Assert.Equal(0, viewModel.EventosEsteMes);
        Assert.Equal(0m, viewModel.SaldoAtual);
        Assert.Equal(0m, viewModel.CrescimentoPercentual);
        Assert.False(viewModel.IsLoading);
    }
}