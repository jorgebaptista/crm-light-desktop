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
    public async Task AddItemAsync_DoesNotCreateStockEntryAutomatically()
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
        Assert.Empty(stockEntries);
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
        var entry = await service.AddStockEntryAsync(item.ID, 50, "New shipment", 2500, null);
        var entries = await service.GetStockEntriesAsync(item.ID);

        // Assert
        Assert.Single(entries);
        Assert.Equal(50, entries[0].QuantityChange);
        Assert.Equal(2500, entries[0].CostCents);
        Assert.Equal("New shipment", entries[0].Notes);
    }

    [Fact]
    public async Task AddStockEntryAsync_WithCost_CreatesTransaction()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Cost Item" };
        await service.AddItemAsync(item);

        var entry = await service.AddStockEntryAsync(item.ID, 10, "Purchase", 3200, null);

        Assert.NotNull(entry.TransactionId);
        var transaction = await db.Transactions.FindAsync(entry.TransactionId!.Value);
        Assert.NotNull(transaction);
        Assert.Equal(TransactionType.EquipmentPurchase, transaction!.Type);
        Assert.Equal(3200, transaction.ExpenseCents);
    }

    [Fact]
    public async Task GetStockEntriesAsync_ReturnsAllForItem()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Test Item" };
        await service.AddItemAsync(item);

        await service.AddStockEntryAsync(item.ID, 10, "Initial", 0, null);
        await service.AddStockEntryAsync(item.ID, 20, "Entry 1", 0, null);
        await service.AddStockEntryAsync(item.ID, 15, "Entry 2", 0, null);

        // Act
        var entries = await service.GetStockEntriesAsync(item.ID);

        // Assert
        Assert.Equal(3, entries.Count);
        Assert.Equal(45, entries.Sum(e => e.QuantityChange));
    }

    [Fact]
    public async Task GetStockEntriesAsync_IncludesAttachments()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Item", InitialStock = 0 };
        await service.AddItemAsync(item);

        var entry = await service.AddStockEntryAsync(item.ID, 5, "Invoice", 0, null);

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
        await service.VoidSaleAsync(sale2.ID, "Test void");

        // Act
        var soldByItem = await service.GetSoldByItemAsync();

        // Assert
        Assert.Equal(5, soldByItem[item1.ID]); // voided sale excluded
        Assert.Equal(7, soldByItem[item2.ID]);
    }

    [Fact]
    public async Task GetStockTotalByItemAsync_CalculatesCorrectly()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        var item1 = new EquipmentItem { Name = "Item 1" };
        var item2 = new EquipmentItem { Name = "Item 2" };
        await service.AddItemAsync(item1);
        await service.AddItemAsync(item2);

        await service.AddStockEntryAsync(item1.ID, 20, "Initial", 0, null);
        await service.AddStockEntryAsync(item1.ID, 10, "Restock", 0, null);
        await service.AddStockEntryAsync(item2.ID, 30, "Initial", 0, null);
        await service.AddStockEntryAsync(item2.ID, 5, "Restock", 0, null);

        // Act
        var stockByItem = await service.GetStockTotalByItemAsync();

        // Assert
        Assert.Equal(30, stockByItem[item1.ID]);
        Assert.Equal(35, stockByItem[item2.ID]);
    }

    [Fact]
    public async Task GetFinancialSnapshotByItemAsync_ComputesBalancesCorrectly()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var item = new EquipmentItem { Name = "T-Shirt" };
        await service.AddItemAsync(item);

        await service.AddStockEntryAsync(item.ID, 10, "Initial", 5000, null);
        await service.AddStockEntryAsync(item.ID, 5, "Restock", 3000, null);
        await service.AddStockEntryAsync(item.ID, -2, "Damaged", 0, null);

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 8, UnitPriceCents = 1500 };
        await service.AddSaleAsync(sale);

        var snapshots = await service.GetFinancialSnapshotByItemAsync();
        var snapshot = snapshots[item.ID];

        Assert.Equal(15, snapshot.TotalStockAdded);
        Assert.Equal(-2, snapshot.StockAdjustmentDelta);
        Assert.Equal(8, snapshot.TotalSold);
        Assert.Equal(8000, snapshot.TotalStockCostCents);
        Assert.Equal(12000, snapshot.TotalRevenueCents);
        Assert.Equal(4000, snapshot.NetCents);
        Assert.Equal(5, snapshot.StockOnHand);
    }

    [Fact]
    public async Task GetFinancialSnapshotByItemAsync_IgnoresVoidedRecords()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Cap" };
        await service.AddItemAsync(item);

        await service.AddStockEntryAsync(item.ID, 10, "Initial", 5000, null);
        var entryToVoid = await service.AddStockEntryAsync(item.ID, 5, "Restock", 2500, null);

        var sale1 = new EquipmentSale { ItemId = item.ID, Quantity = 4, UnitPriceCents = 1000 };
        var sale2 = new EquipmentSale { ItemId = item.ID, Quantity = 3, UnitPriceCents = 900 };

        await service.AddSaleAsync(sale1);
        await service.AddSaleAsync(sale2);

        await service.VoidSaleAsync(sale1.ID, "Returned");
        await service.VoidStockEntryAsync(entryToVoid.ID, "Invoice error");

        var snapshot = (await service.GetFinancialSnapshotByItemAsync())[item.ID];

        Assert.Equal(10, snapshot.TotalStockAdded);
        Assert.Equal(0, snapshot.StockAdjustmentDelta);
        Assert.Equal(3, snapshot.TotalSold);
        Assert.Equal(5000, snapshot.TotalStockCostCents);
        Assert.Equal(2700, snapshot.TotalRevenueCents);
        Assert.Equal(-2300, snapshot.NetCents);
        Assert.Equal(7, snapshot.StockOnHand);
    }

    [Fact]
    public async Task AddSaleAsync_WithMultipleItems_SaleIsAssociatedWithCorrectItem()
    {
        // Arrange - This test verifies sales go to the correct item (regression test for expansion state bug)
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        // Create 3 items to simulate the reported bug scenario
        var item1 = new EquipmentItem { Name = "Item 1" };
        var item2 = new EquipmentItem { Name = "Item 2" };
        var item3 = new EquipmentItem { Name = "Item 3" };

        await service.AddItemAsync(item1);
        await service.AddItemAsync(item2);
        await service.AddItemAsync(item3);

        // Add stock to each item so we can sell
        await service.AddStockEntryAsync(item1.ID, 10, "Initial stock", 1000, null);
        await service.AddStockEntryAsync(item2.ID, 10, "Initial stock", 2000, null);
        await service.AddStockEntryAsync(item3.ID, 10, "Initial stock", 3000, null);

        // Act - Record a sale explicitly for item 2
        var sale = new EquipmentSale { ItemId = item2.ID, Quantity = 3, UnitPriceCents = 500 };
        await service.AddSaleAsync(sale);

        // Assert - The sale must be associated with item 2, not item 1 or item 3
        var salesForItem1 = await service.GetSalesForItemAsync(item1.ID);
        var salesForItem2 = await service.GetSalesForItemAsync(item2.ID);
        var salesForItem3 = await service.GetSalesForItemAsync(item3.ID);

        Assert.Empty(salesForItem1);
        Assert.Single(salesForItem2);
        Assert.Empty(salesForItem3);
        Assert.Equal(item2.ID, salesForItem2[0].ItemId);
        Assert.Equal(3, salesForItem2[0].Quantity);
    }

    [Fact]
    public async Task AddStockEntryAsync_WithMultipleItems_StockIsAssociatedWithCorrectItem()
    {
        // Arrange - This test verifies stock entries go to the correct item (regression test for expansion state bug)
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;

        var service = CreateService(db);

        // Create 3 items to simulate the reported bug scenario
        var item1 = new EquipmentItem { Name = "Item 1" };
        var item2 = new EquipmentItem { Name = "Item 2" };
        var item3 = new EquipmentItem { Name = "Item 3" };

        await service.AddItemAsync(item1);
        await service.AddItemAsync(item2);
        await service.AddItemAsync(item3);

        // Act - Add stock explicitly to item 2
        await service.AddStockEntryAsync(item2.ID, 5, "Stock for item 2", 250, null);

        // Assert - The stock entry must be associated with item 2, not item 1 or item 3
        var stockForItem1 = await service.GetStockEntriesAsync(item1.ID);
        var stockForItem2 = await service.GetStockEntriesAsync(item2.ID);
        var stockForItem3 = await service.GetStockEntriesAsync(item3.ID);

        Assert.Empty(stockForItem1);
        Assert.Single(stockForItem2);
        Assert.Empty(stockForItem3);
        Assert.Equal(item2.ID, stockForItem2[0].ItemId);
        Assert.Equal(5, stockForItem2[0].QuantityChange);
    }
}