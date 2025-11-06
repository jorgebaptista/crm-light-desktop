using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class EquipmentServiceTests
{
    private static EquipmentService CreateService(AppDbContext db)
    {
        var transactionService = new TransactionService(db);
        return new EquipmentService(db, transactionService);
    }

    [Fact]
    public async Task GetAllItemsAsync_WithNoData_ReturnsEmptyList()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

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

        var service = CreateService(db);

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

        var service = CreateService(db);

        var item = new EquipmentItem
        {
            Name = "Test Item",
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

        var service = CreateService(db);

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

        var service = CreateService(db);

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

        var service = CreateService(db);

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

        var service = CreateService(db);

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

        var service = CreateService(db);

        var item = new EquipmentItem { Name = "To Delete" };
        await service.AddItemAsync(item);

        // Act
        await service.DeleteItemAsync(item.ID);
        var items = await service.GetAllItemsAsync();

        // Assert
        Assert.Empty(items);
    }

    [Fact]
    public async Task AddSaleAsync_WithoutAttributes_SavesCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        var sale = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 5,
            UnitPriceCents = 2000
        };

        // Act
        await service.AddSaleAsync(sale);
        var sales = await service.GetSalesForItemAsync(item.ID);

        // Assert
        Assert.Single(sales);
        Assert.Equal(5, sales[0].Quantity);
    }

    [Fact]
    public async Task DeleteSaleAsync_ExistingSale_DeletesSuccessfully()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 2, UnitPriceCents = 1000 };
        await service.AddSaleAsync(sale);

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

        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        var sale1 = new EquipmentSale { ItemId = item.ID, Quantity = 2, UnitPriceCents = 1000 };
        var sale2 = new EquipmentSale { ItemId = item.ID, Quantity = 3, UnitPriceCents = 1500 };

        await service.AddSaleAsync(sale1);
        await service.AddSaleAsync(sale2);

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

        var service = CreateService(db);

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

        var service = CreateService(db);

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
    public async Task GetStockEntriesAsync_IncludesAttachments()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Item", InitialStock = 0 };
        await service.AddItemAsync(item);

        var entry = await service.AddStockEntryAsync(item.ID, 5, "Invoice");

        var attachment = new Attachment
        {
            Type = AttachmentType.StockInvoice,
            FileName = "invoice.pdf",
            FilePath = "C:\\files\\invoice.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 128,
            CreatedUtc = DateTime.UtcNow,
            StockEntryId = entry.ID
        };

        db.Attachments.Add(attachment);
        await db.SaveChangesAsync();

        entry.AttachmentId = attachment.ID;
        await db.SaveChangesAsync();

        // Act
        var entries = await service.GetStockEntriesAsync(item.ID);

        // Assert
        Assert.NotNull(entries.First().Attachment);
        Assert.Equal("invoice.pdf", entries.First().Attachment!.FileName);
    }

    [Fact]
    public async Task GetSoldByItemAsync_CalculatesCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        var item1 = new EquipmentItem { Name = "Item 1" };
        var item2 = new EquipmentItem { Name = "Item 2" };
        await service.AddItemAsync(item1);
        await service.AddItemAsync(item2);

        var sale1 = new EquipmentSale { ItemId = item1.ID, Quantity = 5, UnitPriceCents = 1000 };
        var sale2 = new EquipmentSale { ItemId = item1.ID, Quantity = 3, UnitPriceCents = 1000 };
        var sale3 = new EquipmentSale { ItemId = item2.ID, Quantity = 7, UnitPriceCents = 1000 };

        await service.AddSaleAsync(sale1);
        await service.AddSaleAsync(sale2);
        await service.AddSaleAsync(sale3);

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

        var service = CreateService(db);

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
}
