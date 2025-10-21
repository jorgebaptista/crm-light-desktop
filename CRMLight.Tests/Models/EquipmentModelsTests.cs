using CRMLight.Core.Models;

namespace CRMLight.Tests.Models;

public class EquipmentModelsTests
{
    #region EquipmentItem Tests

    [Fact]
    public void EquipmentItem_DefaultValues_AreSetCorrectly()
    {
        // Arrange & Act
        var item = new EquipmentItem();

        // Assert
        Assert.Equal(0, item.ID);
        Assert.Equal(string.Empty, item.Name); // Initialized to empty string
        Assert.Null(item.DefaultPriceCents);
        Assert.Null(item.PriceSocioCents);
        Assert.Null(item.PriceClienteCents);
        Assert.Equal(0, item.InitialStock);
        Assert.Null(item.Comment);
    }

    [Fact]
    public void EquipmentItem_SetAllProperties_WorksCorrectly()
    {
        // Arrange
        var item = new EquipmentItem
        {
            ID = 1,
            Name = "Test Item",
            DefaultPriceCents = 2500,
            PriceSocioCents = 2000,
            PriceClienteCents = 3000,
            InitialStock = 50,
            Comment = "Test comment"
        };

        // Assert
        Assert.Equal(1, item.ID);
        Assert.Equal("Test Item", item.Name);
        Assert.Equal(2500, item.DefaultPriceCents);
        Assert.Equal(2000, item.PriceSocioCents);
        Assert.Equal(3000, item.PriceClienteCents);
        Assert.Equal(50, item.InitialStock);
        Assert.Equal("Test comment", item.Comment);
    }

    [Fact]
    public void EquipmentItem_NullablePrices_CanBeNull()
    {
        // Arrange & Act
        var item = new EquipmentItem
        {
            Name = "Test",
            DefaultPriceCents = null,
            PriceSocioCents = null,
            PriceClienteCents = null
        };

        // Assert
        Assert.Null(item.DefaultPriceCents);
        Assert.Null(item.PriceSocioCents);
        Assert.Null(item.PriceClienteCents);
    }

    #endregion EquipmentItem Tests

    #region EquipmentSale Tests

    [Fact]
    public void EquipmentSale_DefaultValues_AreSetCorrectly()
    {
        // Arrange & Act
        var sale = new EquipmentSale();

        // Assert
        Assert.Equal(0, sale.ID);
        Assert.Equal(0, sale.ItemId);
        Assert.NotEqual(default, sale.When); // Should have timestamp
        Assert.Equal(0, sale.Quantity);
        Assert.Equal(0, sale.UnitPriceCents);
        Assert.Null(sale.SocioId);
        Assert.Null(sale.ClienteId);
        Assert.Null(sale.EventoId);
        Assert.Null(sale.Notes);
        Assert.Null(sale.Item);
        Assert.Null(sale.Socio);
        Assert.Null(sale.Cliente);
        Assert.Null(sale.Evento);
        Assert.False(sale.IsVoided);
        Assert.Null(sale.VoidedReason);
        Assert.Null(sale.VoidedAt);
        Assert.Null(sale.TransactionId);
        Assert.Null(sale.ReceiptId);
    }

    [Fact]
    public void EquipmentSale_SetAllProperties_WorksCorrectly()
    {
        // Arrange
        var now = DateTime.Now;
        var sale = new EquipmentSale
        {
            ID = 1,
            ItemId = 10,
            When = now,
            Quantity = 5,
            UnitPriceCents = 2500,
            SocioId = 20,
            ClienteId = 30,
            EventoId = 40,
            Notes = "Test sale"
        };

        // Assert
        Assert.Equal(1, sale.ID);
        Assert.Equal(10, sale.ItemId);
        Assert.Equal(now, sale.When);
        Assert.Equal(5, sale.Quantity);
        Assert.Equal(2500, sale.UnitPriceCents);
        Assert.Equal(20, sale.SocioId);
        Assert.Equal(30, sale.ClienteId);
        Assert.Equal(40, sale.EventoId);
        Assert.Equal("Test sale", sale.Notes);
    }

    [Fact]
    public void EquipmentSale_NullableReferences_CanBeNull()
    {
        // Arrange & Act
        var sale = new EquipmentSale
        {
            ItemId = 1,
            Quantity = 1,
            UnitPriceCents = 1000,
            SocioId = null,
            ClienteId = null,
            EventoId = null,
            Notes = null
        };

        // Assert
        Assert.Null(sale.SocioId);
        Assert.Null(sale.ClienteId);
        Assert.Null(sale.EventoId);
        Assert.Null(sale.Notes);
    }

    #endregion EquipmentSale Tests

    #region EquipmentStockEntry Tests

    [Fact]
    public void EquipmentStockEntry_DefaultValues_AreSetCorrectly()
    {
        // Arrange & Act
        var entry = new EquipmentStockEntry();

        // Assert
        Assert.Equal(0, entry.ID);
        Assert.Equal(0, entry.ItemId);
        Assert.NotEqual(default, entry.When); // Should have timestamp
        Assert.Equal(0, entry.QuantityChange);
        Assert.Null(entry.Notes);
        Assert.Null(entry.Item);
    }

    [Fact]
    public void EquipmentStockEntry_SetAllProperties_WorksCorrectly()
    {
        // Arrange
        var now = DateTime.Now;
        var entry = new EquipmentStockEntry
        {
            ID = 1,
            ItemId = 10,
            When = now,
            QuantityChange = 25,
            Notes = "Restock from supplier"
        };

        // Assert
        Assert.Equal(1, entry.ID);
        Assert.Equal(10, entry.ItemId);
        Assert.Equal(now, entry.When);
        Assert.Equal(25, entry.QuantityChange);
        Assert.Equal("Restock from supplier", entry.Notes);
    }

    [Fact]
    public void EquipmentStockEntry_NegativeQuantityChange_IsAllowed()
    {
        // Arrange & Act
        var entry = new EquipmentStockEntry
        {
            ItemId = 1,
            QuantityChange = -10,
            Notes = "Damaged items removed"
        };

        // Assert
        Assert.Equal(-10, entry.QuantityChange);
    }

    #endregion EquipmentStockEntry Tests

    #region Integration Tests

    [Fact]
    public void EquipmentItem_WithStockAndSales_TracksInventory()
    {
        // Arrange
        var item = new EquipmentItem
        {
            ID = 1,
            Name = "Running Shoes",
            InitialStock = 100
        };

        var stockEntry1 = new EquipmentStockEntry
        {
            ItemId = item.ID,
            QuantityChange = 50,
            Notes = "New shipment"
        };

        var stockEntry2 = new EquipmentStockEntry
        {
            ItemId = item.ID,
            QuantityChange = -10,
            Notes = "Damaged items"
        };

        var sale1 = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 20,
            UnitPriceCents = 5000
        };

        var sale2 = new EquipmentSale
        {
            ItemId = item.ID,
            Quantity = 15,
            UnitPriceCents = 5000
        };

        // Calculate stock: Initial + entries - sales
        var totalStock = item.InitialStock +
                        stockEntry1.QuantityChange +
                        stockEntry2.QuantityChange;
        var totalSold = sale1.Quantity + sale2.Quantity;
        var expectedAvailable = totalStock - totalSold;

        // Assert
        Assert.Equal(140, totalStock); // 100 + 50 - 10
        Assert.Equal(35, totalSold); // 20 + 15
        Assert.Equal(105, expectedAvailable); // 140 - 35
    }

    #endregion Integration Tests
}