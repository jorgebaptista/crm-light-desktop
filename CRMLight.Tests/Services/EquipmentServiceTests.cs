using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class EquipmentServiceTests
{
    [Fact]
    public async Task GetAllItemsAsync_WithNoData_ReturnsEmptyList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        // Act
        var items = await service.GetAllItemsAsync();

        // Assert
        Assert.Empty(items);
    }

    [Fact]
    public async Task GetAllItemsAsync_WithMultipleItems_ReturnsOrderedByName()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item1 = new EquipmentItem { Name = "Zebra Item" };
        var item2 = new EquipmentItem { Name = "Apple Item" };
        var item3 = new EquipmentItem { Name = "Banana Item" };

        await service.AddItemAsync(item1);
        await service.AddItemAsync(item2);
        await service.AddItemAsync(item3);

        // Act
        var items = await service.GetAllItemsAsync();

        // Assert
        Assert.Equal(3, items.Count);
        Assert.Equal("Apple Item", items[0].Name);
        Assert.Equal("Banana Item", items[1].Name);
        Assert.Equal("Zebra Item", items[2].Name);
    }

    [Fact]
    public async Task AddItemAsync_NewItem_SavesSuccessfully()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem
        {
            Name = "Test Item",
            Sku = "SKU001",
            DefaultPriceCents = 2500,
            PriceSocioCents = 2000,
            PriceClienteCents = 3000,
            InitialStock = 10,
            Comment = "Test comment"
        };

        // Act
        var added = await service.AddItemAsync(item);

        // Assert
        Assert.NotEqual(0, added.ID);
        Assert.Equal("Test Item", added.Name);
        Assert.Equal("SKU001", added.Sku);
        Assert.Equal(2500, added.DefaultPriceCents);
        Assert.Equal(2000, added.PriceSocioCents);
        Assert.Equal(3000, added.PriceClienteCents);
        Assert.Equal("Test comment", added.Comment);
    }

    [Fact]
    public async Task AddItemAsync_WithInitialStock_CreatesStockEntry()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem
        {
            Name = "Test Item",
            InitialStock = 25
        };

        // Act
        var added = await service.AddItemAsync(item);
        var stockEntries = await service.GetStockEntriesAsync(added.ID);

        // Assert
        Assert.Single(stockEntries);
        Assert.Equal(25, stockEntries[0].QuantityChange);
        Assert.Contains("Initial stock", stockEntries[0].Notes ?? "");
    }

    [Fact]
    public async Task UpdateItemAsync_ExistingItem_UpdatesSuccessfully()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem
        {
            Name = "Original Name",
            DefaultPriceCents = 1000
        };
        await service.AddItemAsync(item);

        // Get a fresh reference to avoid tracking issues
        var items = await service.GetAllItemsAsync();
        var itemToUpdate = items[0];

        // Act
        itemToUpdate.Name = "Updated Name";
        itemToUpdate.DefaultPriceCents = 1500;
        var (updated, wasUpdated) = await service.UpdateItemAsync(itemToUpdate);

        // Assert
        Assert.True(wasUpdated);
        Assert.Equal("Updated Name", updated.Name);
        Assert.Equal(1500, updated.DefaultPriceCents);
    }

    [Fact]
    public async Task UpdateItemAsync_NoChanges_ReturnsFalse()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "Test Item", DefaultPriceCents = 1000 };
        await service.AddItemAsync(item);

        // Act - Update with same values
        var (updated, wasUpdated) = await service.UpdateItemAsync(item);

        // Assert
        Assert.False(wasUpdated);
        Assert.Equal("Test Item", updated.Name);
    }

    [Fact]
    public async Task UpdateItemAsync_NonExistingItem_CreatesNew()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { ID = 999, Name = "Non-existing" };

        // Act
        var (updated, wasUpdated) = await service.UpdateItemAsync(item);

        // Assert
        Assert.True(wasUpdated);
        // Note: Service doesn't reset ID, so it keeps the provided ID
        Assert.Equal(999, updated.ID);
        Assert.Equal("Non-existing", updated.Name);
    }

    [Fact]
    public async Task DeleteItemAsync_ExistingItem_DeletesSuccessfully()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "To Delete" };
        await service.AddItemAsync(item);

        // Act
        await service.DeleteItemAsync(item.ID);
        var items = await service.GetAllItemsAsync();

        // Assert
        Assert.Empty(items);
    }

    [Fact]
    public async Task AddSaleAsync_WithAttributes_SavesCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        var sale = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 3,
            UnitPriceCents = 1500,
            Notes = "Test sale"
        };

        var attributes = new List<(string Name, string Value)>
        {
            ("Size", "Large"),
            ("Color", "Blue")
        };

        // Act
        await service.AddSaleAsync(sale, attributes);
        var sales = await service.GetSalesForItemAsync(item.ID);

        // Assert
        Assert.Single(sales);
        Assert.Equal(3, sales[0].Quantity);
        Assert.Equal(1500, sales[0].UnitPriceCents);
        Assert.Equal(2, sales[0].Attributes.Count);
        Assert.Contains(sales[0].Attributes, a => a.Value == "Large");
        Assert.Contains(sales[0].Attributes, a => a.Value == "Blue");
    }

    [Fact]
    public async Task AddSaleAsync_WithoutAttributes_SavesCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        var sale = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 5,
            UnitPriceCents = 2000
        };

        // Act
        await service.AddSaleAsync(sale, new List<(string Name, string Value)>());
        var sales = await service.GetSalesForItemAsync(item.ID);

        // Assert
        Assert.Single(sales);
        Assert.Equal(5, sales[0].Quantity);
        Assert.Empty(sales[0].Attributes);
    }

    [Fact]
    public async Task DeleteSaleAsync_ExistingSale_DeletesSuccessfully()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 2, UnitPriceCents = 1000 };
        await service.AddSaleAsync(sale, new List<(string Name, string Value)>());

        var sales = await service.GetSalesForItemAsync(item.ID);
        var saleId = sales[0].ID;

        // Act
        await service.DeleteSaleAsync(saleId);
        sales = await service.GetSalesForItemAsync(item.ID);

        // Assert
        Assert.Empty(sales);
    }

    [Fact]
    public async Task GetSalesForItemAsync_WithMultipleSales_ReturnsAll()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        var sale1 = new EquipmentSale { ItemId = item.ID, Quantity = 2, UnitPriceCents = 1000 };
        var sale2 = new EquipmentSale { ItemId = item.ID, Quantity = 3, UnitPriceCents = 1500 };

        await service.AddSaleAsync(sale1, new List<(string Name, string Value)>());
        await service.AddSaleAsync(sale2, new List<(string Name, string Value)>());

        // Act
        var sales = await service.GetSalesForItemAsync(item.ID);

        // Assert
        Assert.Equal(2, sales.Count);
        Assert.Contains(sales, s => s.Quantity == 2);
        Assert.Contains(sales, s => s.Quantity == 3);
    }

    [Fact]
    public async Task AddStockEntryAsync_AddsSuccessfully()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        // Act
        await service.AddStockEntryAsync(item.ID, 50, "New shipment");
        var entries = await service.GetStockEntriesAsync(item.ID);

        // Assert
        // When InitialStock is 0, no initial stock entry is created
        Assert.Single(entries);
        Assert.Equal(50, entries[0].QuantityChange);
        Assert.Equal("New shipment", entries[0].Notes);
    }

    [Fact]
    public async Task GetStockEntriesAsync_ReturnsAllForItem()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "Test Item", InitialStock = 10 };
        await service.AddItemAsync(item);

        await service.AddStockEntryAsync(item.ID, 20, "Entry 1");
        await service.AddStockEntryAsync(item.ID, 15, "Entry 2");

        // Act
        var entries = await service.GetStockEntriesAsync(item.ID);

        // Assert
        Assert.Equal(3, entries.Count); // Initial + 2 new
        Assert.Equal(45, entries.Sum(e => e.QuantityChange)); // 10 + 20 + 15
    }

    [Fact]
    public async Task GetSoldByItemAsync_CalculatesCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item1 = new EquipmentItem { Name = "Item 1" };
        var item2 = new EquipmentItem { Name = "Item 2" };
        await service.AddItemAsync(item1);
        await service.AddItemAsync(item2);

        var sale1 = new EquipmentSale { ItemId = item1.ID, Quantity = 5, UnitPriceCents = 1000 };
        var sale2 = new EquipmentSale { ItemId = item1.ID, Quantity = 3, UnitPriceCents = 1000 };
        var sale3 = new EquipmentSale { ItemId = item2.ID, Quantity = 7, UnitPriceCents = 1000 };

        await service.AddSaleAsync(sale1, new List<(string Name, string Value)>());
        await service.AddSaleAsync(sale2, new List<(string Name, string Value)>());
        await service.AddSaleAsync(sale3, new List<(string Name, string Value)>());

        // Act
        var soldByItem = await service.GetSoldByItemAsync();

        // Assert
        Assert.Equal(8, soldByItem[item1.ID]); // 5 + 3
        Assert.Equal(7, soldByItem[item2.ID]);
    }

    [Fact]
    public async Task GetStockTotalByItemAsync_CalculatesCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item1 = new EquipmentItem { Name = "Item 1", InitialStock = 20 };
        var item2 = new EquipmentItem { Name = "Item 2", InitialStock = 30 };
        await service.AddItemAsync(item1);
        await service.AddItemAsync(item2);

        await service.AddStockEntryAsync(item1.ID, 10, "Restock");
        await service.AddStockEntryAsync(item2.ID, 5, "Restock");

        // Act
        var stockByItem = await service.GetStockTotalByItemAsync();

        // Assert
        Assert.Equal(30, stockByItem[item1.ID]); // 20 + 10
        Assert.Equal(35, stockByItem[item2.ID]); // 30 + 5
    }

    [Fact]
    public async Task EnsureAttributeDefinitionExistsAsync_NewDefinition_Creates()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        // Act
        await service.EnsureAttributeDefinitionExistsAsync("Size");
        await service.EnsureAttributeDefinitionExistsAsync("Color");

        var definitions = await service.GetAttributeDefinitionsAsync();

        // Assert
        Assert.Equal(2, definitions.Count);
        Assert.Contains("Size", definitions);
        Assert.Contains("Color", definitions);
    }

    [Fact]
    public async Task EnsureAttributeDefinitionExistsAsync_ExistingDefinition_DoesNotDuplicate()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        // Act
        await service.EnsureAttributeDefinitionExistsAsync("Size");
        await service.EnsureAttributeDefinitionExistsAsync("size"); // Different case
        await service.EnsureAttributeDefinitionExistsAsync("Size"); // Same case

        var definitions = await service.GetAttributeDefinitionsAsync();

        // Assert
        Assert.Single(definitions); // Should only have one
    }

    [Fact]
    public async Task EnsureAttributeDefinitionExistsAsync_NullOrWhitespace_DoesNothing()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        // Act
        await service.EnsureAttributeDefinitionExistsAsync(null);
        await service.EnsureAttributeDefinitionExistsAsync("");
        await service.EnsureAttributeDefinitionExistsAsync("   ");

        var definitions = await service.GetAttributeDefinitionsAsync();

        // Assert
        Assert.Empty(definitions);
    }

    [Fact]
    public async Task GetAttributeValueSuggestionsAsync_ReturnsDistinctValues()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        var sale1 = new EquipmentSale { ItemId = item.ID, Quantity = 1, UnitPriceCents = 1000 };
        var sale2 = new EquipmentSale { ItemId = item.ID, Quantity = 1, UnitPriceCents = 1000 };
        var sale3 = new EquipmentSale { ItemId = item.ID, Quantity = 1, UnitPriceCents = 1000 };

        await service.AddSaleAsync(sale1, new List<(string Name, string Value)> { ("Size", "Small") });
        await service.AddSaleAsync(sale2, new List<(string Name, string Value)> { ("Size", "Medium") });
        await service.AddSaleAsync(sale3, new List<(string Name, string Value)> { ("Size", "Small") }); // Duplicate

        // Act
        var suggestions = await service.GetAttributeValueSuggestionsAsync(item.ID, "Size");

        // Assert
        Assert.Equal(2, suggestions.Count); // Should be distinct
        Assert.Contains("Small", suggestions);
        Assert.Contains("Medium", suggestions);
    }

    [Fact]
    public async Task GetAttributeDefinitionsAsync_ReturnsOrderedList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = new EquipmentService(db);

        await service.EnsureAttributeDefinitionExistsAsync("Zebra");
        await service.EnsureAttributeDefinitionExistsAsync("Apple");
        await service.EnsureAttributeDefinitionExistsAsync("Banana");

        // Act
        var definitions = await service.GetAttributeDefinitionsAsync();

        // Assert
        Assert.Equal("Apple", definitions[0]);
        Assert.Equal("Banana", definitions[1]);
        Assert.Equal("Zebra", definitions[2]);
    }
}
