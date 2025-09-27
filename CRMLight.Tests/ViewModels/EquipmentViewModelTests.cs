using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.ViewModels;

public class EquipmentViewModelTests
{
    [Fact]
    public async Task LoadAsync_WithNoData_LoadsEmptyCollections()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);

        // Act
        await viewModel.LoadAsync();

        // Assert
        Assert.Empty(viewModel.Items);
        Assert.Empty(viewModel.Sales);
        Assert.Empty(viewModel.StockEntries);
        Assert.Empty(viewModel.AttributeDefinitions);
        Assert.Empty(viewModel.Socios);
        Assert.Empty(viewModel.Clientes);
        Assert.Empty(viewModel.Eventos);
    }

    [Fact]
    public async Task AddItemAsync_NewItem_AddsAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);

        var item = new EquipmentItem
        {
            Name = "Test Item",
            Comment = "Test Comment",
            DefaultPriceCents = 2500
        };

        // Act
        var added = await viewModel.AddItemAsync(item);

        // Assert
        Assert.NotNull(added);
        Assert.True(added.ID > 0);
        Assert.Single(viewModel.Items);
        Assert.Equal("Test Item", viewModel.Items[0].Name);
    }

    [Fact]
    public async Task UpdateItemAsync_ExistingItem_UpdatesAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem
        {
            Name = "Original Name",
            Comment = "Original Comment",
            DefaultPriceCents = 2000
        };
        await equipmentService.AddItemAsync(item);

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadAsync();

        // Act - Get the item from the loaded list to ensure it's properly tracked
        var loadedItem = viewModel.Items[0];
        loadedItem.Name = "Updated Name";
        loadedItem.DefaultPriceCents = 2500;
        var (updatedItem, wasUpdated) = await viewModel.UpdateItemAsync(loadedItem);

        // Assert
        Assert.True(wasUpdated);
        Assert.Equal("Updated Name", updatedItem.Name);
        Assert.Equal(2500, updatedItem.DefaultPriceCents);
        Assert.Single(viewModel.Items);
        Assert.Equal("Updated Name", viewModel.Items[0].Name);
    }

    [Fact]
    public async Task DeleteItemAsync_ExistingItem_DeletesAndReloadsData()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "To Delete", DefaultPriceCents = 1000 };
        await equipmentService.AddItemAsync(item);

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadAsync();

        Assert.Single(viewModel.Items);

        // Act
        await viewModel.DeleteItemAsync(item.ID);

        // Assert
        Assert.Empty(viewModel.Items);
    }

    [Fact]
    public async Task LoadSalesAsync_WithSalesAndStock_LoadsCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 2000 };
        await equipmentService.AddItemAsync(item);

        // Add stock
        await equipmentService.AddStockEntryAsync(item.ID, 10, "Initial stock");

        // Add a sale
        var socio = new Socio { NomeCompleto = "Test Member" };
        await socioService.AddSocioAsync(socio);

        var sale = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 2,
            UnitPriceCents = 2000,
            SocioId = socio.ID,
            When = DateTime.Today
        };
        await equipmentService.AddSaleAsync(sale, new List<(string Name, string Value)>());

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);

        // Act
        await viewModel.LoadSalesAsync(item.ID);

        // Assert
        Assert.Single(viewModel.Sales);
        Assert.Single(viewModel.StockEntries);
        Assert.Equal(2, viewModel.TotalSold);
        Assert.Equal(8, viewModel.StockLeft); // 10 - 2
        Assert.Equal(4000, viewModel.TotalRevenueCents); // 2 * 2000
    }

    [Fact]
    public async Task TotalSold_SumsAllSaleQuantities()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 1000 };
        await equipmentService.AddItemAsync(item);

        var socio = new Socio { NomeCompleto = "Test Member" };
        await socioService.AddSocioAsync(socio);

        var sale1 = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 3,
            UnitPriceCents = 1000,
            SocioId = socio.ID,
            When = DateTime.Today
        };
        var sale2 = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 2,
            UnitPriceCents = 1000,
            SocioId = socio.ID,
            When = DateTime.Today
        };

        await equipmentService.AddSaleAsync(sale1, new List<(string Name, string Value)>());
        await equipmentService.AddSaleAsync(sale2, new List<(string Name, string Value)>());

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadSalesAsync(item.ID);

        // Act & Assert
        Assert.Equal(5, viewModel.TotalSold); // 3 + 2
    }

    [Fact]
    public async Task StockLeft_IsStockMinusSold()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 1000 };
        await equipmentService.AddItemAsync(item);

        // Add stock entries
        await equipmentService.AddStockEntryAsync(item.ID, 20, "First batch");
        await equipmentService.AddStockEntryAsync(item.ID, 10, "Second batch");

        // Add sales
        var socio = new Socio { NomeCompleto = "Test Member" };
        await socioService.AddSocioAsync(socio);

        var sale = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 7,
            UnitPriceCents = 1000,
            SocioId = socio.ID,
            When = DateTime.Today
        };
        await equipmentService.AddSaleAsync(sale, new List<(string Name, string Value)>());

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadSalesAsync(item.ID);

        // Act & Assert
        Assert.Equal(23, viewModel.StockLeft); // (20 + 10) - 7
    }

    [Fact]
    public async Task TotalRevenueCents_CalculatesCorrectRevenue()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 1000 };
        await equipmentService.AddItemAsync(item);

        var socio = new Socio { NomeCompleto = "Test Member" };
        await socioService.AddSocioAsync(socio);

        var sale1 = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 3,
            UnitPriceCents = 1500, // €15
            SocioId = socio.ID,
            When = DateTime.Today
        };
        var sale2 = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 2,
            UnitPriceCents = 2000, // €20
            SocioId = socio.ID,
            When = DateTime.Today
        };

        await equipmentService.AddSaleAsync(sale1, new List<(string Name, string Value)>());
        await equipmentService.AddSaleAsync(sale2, new List<(string Name, string Value)>());

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadSalesAsync(item.ID);

        // Act & Assert
        Assert.Equal(8500, viewModel.TotalRevenueCents); // (3 * 1500) + (2 * 2000) = 4500 + 4000
    }

    [Fact]
    public async Task AddSaleAsync_WithAttributes_AddsSaleAndUpdatesAggregates()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 2000 };
        await equipmentService.AddItemAsync(item);

        var socio = new Socio { NomeCompleto = "Test Member" };
        await socioService.AddSocioAsync(socio);

        await equipmentService.AddStockEntryAsync(item.ID, 10, "Stock");

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadSalesAsync(item.ID);

        var sale = new EquipmentSale
        {
            Quantity = 2,
            UnitPriceCents = 2000,
            SocioId = socio.ID,
            When = DateTime.Today
        };

        var attributes = new List<(string Name, string Value)>
        {
            ("Size", "Large"),
            ("Color", "Blue")
        };

        // Act
        await viewModel.AddSaleAsync(sale, attributes);

        // Assert
        Assert.Single(viewModel.Sales);
        Assert.Equal(2, viewModel.TotalSold);
        Assert.Equal(8, viewModel.StockLeft); // 10 - 2
        Assert.Equal(4000, viewModel.TotalRevenueCents);
    }

    [Fact]
    public async Task DeleteSaleAsync_ExistingSale_DeletesAndUpdatesAggregates()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 1000 };
        await equipmentService.AddItemAsync(item);

        var socio = new Socio { NomeCompleto = "Test Member" };
        await socioService.AddSocioAsync(socio);

        var sale = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 5,
            UnitPriceCents = 1000,
            SocioId = socio.ID,
            When = DateTime.Today
        };
        await equipmentService.AddSaleAsync(sale, new List<(string Name, string Value)>());

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadSalesAsync(item.ID);

        Assert.Single(viewModel.Sales);
        var saleId = viewModel.Sales[0].ID;

        // Act
        await viewModel.DeleteSaleAsync(saleId);

        // Assert
        Assert.Empty(viewModel.Sales);
        Assert.Equal(0, viewModel.TotalSold);
        Assert.Equal(0, viewModel.TotalRevenueCents);
    }

    [Fact]
    public async Task AddStockAsync_AddsStockAndUpdatesAggregates()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 1000 };
        await equipmentService.AddItemAsync(item);

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadSalesAsync(item.ID);

        Assert.Empty(viewModel.StockEntries);
        Assert.Equal(0, viewModel.StockLeft);

        // Act
        await viewModel.AddStockAsync(item.ID, 15, "New stock");

        // Assert
        Assert.Single(viewModel.StockEntries);
        Assert.Equal(15, viewModel.StockLeft);
    }

    [Fact]
    public async Task GetStockLeftForItem_CalculatesCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 1000 };
        await equipmentService.AddItemAsync(item);

        await equipmentService.AddStockEntryAsync(item.ID, 30, "Stock");

        var socio = new Socio { NomeCompleto = "Test Member" };
        await socioService.AddSocioAsync(socio);

        var sale = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 12,
            UnitPriceCents = 1000,
            SocioId = socio.ID,
            When = DateTime.Today
        };
        await equipmentService.AddSaleAsync(sale, new List<(string Name, string Value)>());

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadAsync();

        // Act
        var stockLeft = viewModel.GetStockLeftForItem(item.ID);

        // Assert
        Assert.Equal(18, stockLeft); // 30 - 12
    }

    [Fact]
    public async Task AttributeTotals_AggregatesAttributesByQuantity()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var equipmentService = CreateEquipmentService(db);
        var socioService = CreateSocioService(db);
        var clienteService = CreateClienteService(db);
        var eventoService = CreateEventoService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 1000 };
        await equipmentService.AddItemAsync(item);

        var socio = new Socio { NomeCompleto = "Test Member" };
        await socioService.AddSocioAsync(socio);

        // Sale 1: 3 items with Size=Large
        var sale1 = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 3,
            UnitPriceCents = 1000,
            SocioId = socio.ID,
            When = DateTime.Today
        };
        await equipmentService.AddSaleAsync(sale1, new List<(string Name, string Value)> { ("Size", "Large") });

        // Sale 2: 2 items with Size=Small
        var sale2 = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 2,
            UnitPriceCents = 1000,
            SocioId = socio.ID,
            When = DateTime.Today
        };
        await equipmentService.AddSaleAsync(sale2, new List<(string Name, string Value)> { ("Size", "Small") });

        var viewModel = new EquipmentViewModel(equipmentService, socioService, clienteService, eventoService);
        await viewModel.LoadSalesAsync(item.ID);

        // Act
        var attributeTotals = viewModel.AttributeTotals;

        // Assert
        Assert.Contains("Size", attributeTotals.Keys);
        Assert.Equal(3, attributeTotals["Size"]["Large"]);
        Assert.Equal(2, attributeTotals["Size"]["Small"]);
    }

    // Helper methods to create services
    private static EquipmentService CreateEquipmentService(CRMLight.Core.Data.AppDbContext db)
    {
        return new EquipmentService(db);
    }

    private static SocioService CreateSocioService(CRMLight.Core.Data.AppDbContext db)
    {
        var socioRepo = new GenericRepository<Socio>(db);
        return new SocioService(socioRepo);
    }

    private static ClienteService CreateClienteService(CRMLight.Core.Data.AppDbContext db)
    {
        var clienteRepo = new GenericRepository<Cliente>(db);
        return new ClienteService(clienteRepo);
    }

    private static EventoService CreateEventoService(CRMLight.Core.Data.AppDbContext db)
    {
        var eventoRepo = new GenericRepository<Evento>(db);
        var eventoSocioRepo = new GenericRepository<EventoSocio>(db);
        var eventoClienteRepo = new GenericRepository<EventoCliente>(db);
        return new EventoService(eventoRepo, eventoSocioRepo, eventoClienteRepo, db);
    }
}
