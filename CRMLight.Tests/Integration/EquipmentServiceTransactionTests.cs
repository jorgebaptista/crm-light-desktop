using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests for EquipmentService Transaction creation.
/// Validates that equipment sales create correct Transactions for Balance calculations.
/// </summary>
public class EquipmentServiceTransactionTests
{
    private static EquipmentService CreateService(AppDbContext db)
    {
        var transactionService = new TransactionService(db);
        return new EquipmentService(db, transactionService, null);
    }

    [Fact]
    public async Task AddSale_ToSocio_CreatesTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var socio = new Socio { NomeCompleto = "John Doe" };
        db.Socios.Add(socio);
        var item = new EquipmentItem { Name = "Test Item", InitialStock = 10, DefaultPriceCents = 1000 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 2, UnitPriceCents = 1000, SocioId = socio.ID };

        // Act
        await service.AddSaleAsync(sale);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
        Assert.Equal(TransactionType.EquipmentSale, transactions[0].Type);
    }

    [Fact]
    public async Task AddSale_ToCliente_CreatesTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var cliente = new Cliente { NomeCompleto = "Jane Smith" };
        db.Clientes.Add(cliente);
        var item = new EquipmentItem { Name = "Test Item", InitialStock = 10, DefaultPriceCents = 500 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 1, UnitPriceCents = 500, ClienteId = cliente.ID };

        // Act
        await service.AddSaleAsync(sale);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
        Assert.Equal(TransactionType.EquipmentSale, transactions[0].Type);
    }

    [Fact]
    public async Task AddSale_AtEvent_CreatesTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var evento = new Evento
        {
            TipoEvento = "Test",
            DataEvento = DateTime.Today,
            PrecoSocio = 1000,
            PrecoCliente = 1500
        };
        db.Eventos.Add(evento);
        var item = new EquipmentItem { Name = "Test Item", InitialStock = 10, DefaultPriceCents = 750 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 3, UnitPriceCents = 750, EventoId = evento.ID };

        // Act
        await service.AddSaleAsync(sale);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
        Assert.Equal(evento.ID, transactions[0].EventoId);
    }

    [Fact]
    public async Task AddSale_TransactionAmount_EqualsUnitPriceTimesQuantity()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Test Item", InitialStock = 10, DefaultPriceCents = 1234 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 5, UnitPriceCents = 1234 };

        // Act
        await service.AddSaleAsync(sale);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
        var expectedAmount = 1234 * 5;
        Assert.Equal(expectedAmount, transactions[0].IncomeCents);
    }

    [Fact]
    public async Task AddSale_TransactionLinksToSale()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Test Item", InitialStock = 10, DefaultPriceCents = 1000 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 2, UnitPriceCents = 1000 };

        // Act
        await service.AddSaleAsync(sale);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
        Assert.Equal(sale.ID, transactions[0].EquipmentSaleId);
        Assert.Equal(transactions[0].ID, sale.TransactionId);
    }

    [Fact]
    public async Task AddSale_TransactionLinksToSocio()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var socio = new Socio { NomeCompleto = "John Doe" };
        db.Socios.Add(socio);
        var item = new EquipmentItem { Name = "Test Item", InitialStock = 10, DefaultPriceCents = 800 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 1, UnitPriceCents = 800, SocioId = socio.ID };

        // Act
        await service.AddSaleAsync(sale);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Single(transactions);
        Assert.Equal(socio.ID, transactions[0].SocioId);
    }

    [Fact]
    public async Task AddSale_ZeroPrice_NoTransaction()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Free Item", InitialStock = 10, DefaultPriceCents = 0 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        var sale = new EquipmentSale { ItemId = item.ID, Quantity = 2, UnitPriceCents = 0 };

        // Act
        await service.AddSaleAsync(sale);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Empty(transactions); // No transaction created for free items
    }

    [Fact]
    public async Task AddSale_MultipleSales_IndependentTransactions()
    {
        // Arrange
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        await using var _ = conn;
        var service = CreateService(db);

        var item = new EquipmentItem { Name = "Test Item", InitialStock = 10, DefaultPriceCents = 1000 };
        db.EquipmentItems.Add(item);
        await db.SaveChangesAsync();

        var sale1 = new EquipmentSale { ItemId = item.ID, Quantity = 1, UnitPriceCents = 1000 };
        var sale2 = new EquipmentSale { ItemId = item.ID, Quantity = 2, UnitPriceCents = 1000 };

        // Act
        await service.AddSaleAsync(sale1);
        await service.AddSaleAsync(sale2);

        // Assert
        var transactions = await db.Transactions.ToListAsync();
        Assert.Equal(2, transactions.Count);
        Assert.Equal(1000, transactions[0].IncomeCents);
        Assert.Equal(2000, transactions[1].IncomeCents);
        Assert.NotEqual(transactions[0].ID, transactions[1].ID);
    }
}
