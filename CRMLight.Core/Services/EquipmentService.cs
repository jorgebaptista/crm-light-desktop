using CRMLight.Core.Data;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

public class EquipmentService(AppDbContext context, TransactionService transactions, ILogger<EquipmentService>? logger = null)
{
    private readonly AppDbContext context = context;
    private readonly TransactionService transactions = transactions;
    private readonly ILogger<EquipmentService>? logger = logger;

    // Items
    public async Task<List<EquipmentItem>> GetAllItemsAsync() =>
        await context.Set<EquipmentItem>().AsNoTracking().OrderBy(i => i.Name).ToListAsync();

    public async Task<EquipmentItem> AddItemAsync(EquipmentItem item)
    {
        logger?.LogInformation("Adding equipment item {Name}", item.Name);
        context.Set<EquipmentItem>().Add(item);
        await context.SaveChangesAsync();
        return item;
    }

    public async Task<(EquipmentItem item, bool wasUpdated)> UpdateItemAsync(EquipmentItem item)
    {
        var existing = await context.Set<EquipmentItem>().FindAsync(item.ID);
        if (existing is null)
        {
            logger?.LogWarning("Updating non-existent item {ItemId}; creating instead", item.ID);
            context.Set<EquipmentItem>().Add(item);
            await context.SaveChangesAsync();
            return (item, true);
        }
        if (existing.Name == item.Name &&
            existing.DefaultPriceCents == item.DefaultPriceCents &&
            existing.PriceSocioCents == item.PriceSocioCents &&
            existing.PriceClienteCents == item.PriceClienteCents &&
            existing.InitialStock == item.InitialStock && existing.Comment == item.Comment)
        {
            logger?.LogWarning("No changes detected for item {ItemId}", item.ID);
            return (existing, false);
        }
        logger?.LogInformation("Updating equipment item {ItemId}", item.ID);
        existing.Name = item.Name;
        existing.DefaultPriceCents = item.DefaultPriceCents;
        existing.PriceSocioCents = item.PriceSocioCents;
        existing.PriceClienteCents = item.PriceClienteCents;
        existing.InitialStock = item.InitialStock;
        existing.Comment = item.Comment;
        await context.SaveChangesAsync();
        return (existing, true);
    }

    public async Task DeleteItemAsync(int id)
    {
        var existing = await context.Set<EquipmentItem>().FindAsync(id);
        if (existing != null)
        {
            logger?.LogInformation("Deleting equipment item {ItemId}", id);
            context.Set<EquipmentItem>().Remove(existing);
            await context.SaveChangesAsync();
        }
        else
        {
            logger?.LogWarning("Attempted to delete non-existent equipment item {ItemId}", id);
        }
    }

    // Sales
    public async Task<List<EquipmentSale>> GetSalesForItemAsync(int itemId)
    {
        return await context.Set<EquipmentSale>()
            .Where(s => s.ItemId == itemId)
            .Include(s => s.Person)
            .Include(s => s.Evento)
            .Include(s => s.Item) // Include item for receipt generation
            .Include(s => s.Receipt) // CRITICAL: Include receipt to display receipt status in UI
                .ThenInclude(r => r!.Attachment)
            .OrderByDescending(s => s.When)
            .ToListAsync();
    }

    public async Task<EquipmentSale> AddSaleAsync(EquipmentSale sale)
    {
        logger?.LogInformation("Adding sale for item {ItemId} Qty {Qty}", sale.ItemId, sale.Quantity);
        context.Set<EquipmentSale>().Add(sale);
        await context.SaveChangesAsync();

        // Create Transaction record (mandatory for all sales with money)
        if (sale.UnitPriceCents > 0)
        {
            try
            {
                var item = await context.Set<EquipmentItem>().FindAsync(sale.ItemId);
                var totalCents = sale.UnitPriceCents * sale.Quantity;

                var transaction = new Transaction
                {
                    TransactionDate = sale.When,
                    Type = TransactionType.EquipmentSale,
                    Description = item?.Name ?? "Equipment",
                    IncomeCents = totalCents,
                    ExpenseCents = 0,
                    EquipmentSaleId = sale.ID,
                    PersonId = sale.PersonId,
                    EventoId = sale.EventoId,
                    Notes = sale.Notes,
                    IsProjected = false,
                    CreatedUtc = DateTime.UtcNow,
                    ModifiedUtc = DateTime.UtcNow
                };

                await transactions.CreateTransactionAsync(transaction);

                // Store the transaction ID in the sale
                sale.TransactionId = transaction.ID;
                await context.SaveChangesAsync();

                logger?.LogInformation("Created Transaction {TransactionId} for EquipmentSale {SaleId}", transaction.ID, sale.ID);
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "Failed to create Transaction for EquipmentSale {SaleId}. Sale saved but Transaction missing!", sale.ID);
                // Don't fail the sale creation if Transaction fails
            }
        }

        return sale;
    }

    public async Task DeleteSaleAsync(int saleId)
    {
        var existing = await context.Set<EquipmentSale>().FindAsync(saleId);
        if (existing != null)
        {
            logger?.LogInformation("Deleting sale {SaleId}", saleId);
            context.Set<EquipmentSale>().Remove(existing);
            await context.SaveChangesAsync();
        }
        else
        {
            logger?.LogWarning("Attempted to delete non-existent sale {SaleId}", saleId);
        }
    }

    /// <summary>
    /// Voids an equipment sale. Also voids the associated transaction and receipt if they exist.
    /// </summary>
    /// <param name="saleId">EquipmentSale ID</param>
    /// <param name="reason">Reason for voiding</param>
    public async Task VoidSaleAsync(int saleId, string reason)
    {
        var sale = await context.Set<EquipmentSale>()
            .Include(s => s.Receipt)
            .FirstOrDefaultAsync(s => s.ID == saleId);

        if (sale == null)
        {
            logger?.LogError("Equipment sale {SaleId} not found", saleId);
            throw new InvalidOperationException("Sale not found");
        }

        if (sale.IsVoided)
        {
            logger?.LogWarning("Equipment sale {SaleId} is already voided", saleId);
            return;
        }

        // Void the sale
        sale.IsVoided = true;
        sale.VoidedReason = reason;
        sale.VoidedAt = DateTime.UtcNow;

        // Void the transaction if it exists
        if (sale.TransactionId.HasValue)
        {
            await transactions.VoidTransactionAsync(sale.TransactionId.Value, reason);
        }

        // Void the receipt if it exists (using ReceiptService would be better but creates circular dependency)
        // The ReceiptManager should handle this when called from UI
        if (sale.ReceiptId.HasValue && sale.Receipt != null && !sale.Receipt.IsVoided)
        {
            logger?.LogInformation("Equipment sale {SaleId} has receipt {ReceiptId} that should be voided separately", saleId, sale.ReceiptId.Value);
        }

        await context.SaveChangesAsync();

        logger?.LogInformation("Voided equipment sale {SaleId} with reason: {Reason}", saleId, reason);
    }

    /// <summary>
    /// Updates an equipment sale with a receipt ID (for generating receipts later).
    /// </summary>
    /// <param name="saleId">Equipment sale ID</param>
    /// <param name="receiptId">Receipt ID to link</param>
    public async Task UpdateSaleReceiptAsync(int saleId, int receiptId)
    {
        var sale = await context.Set<EquipmentSale>().FindAsync(saleId)
            ?? throw new InvalidOperationException("Sale not found");

        sale.ReceiptId = receiptId;
        await context.SaveChangesAsync();

        logger?.LogInformation("Updated equipment sale {SaleId} with receipt {ReceiptId}", saleId, receiptId);
    }

    // Stock entries
    public async Task<List<EquipmentStockEntry>> GetStockEntriesAsync(int itemId)
    {
        return await context.Set<EquipmentStockEntry>()
            .Where(e => e.ItemId == itemId)
            .Include(e => e.Attachment)
            .Include(e => e.Item)
            .OrderByDescending(e => e.When)
            .ToListAsync();
    }

    public async Task<EquipmentStockEntry> AddStockEntryAsync(
        int itemId,
        int quantityChange,
        string? notes,
        int? costCents = null,
        string? noAttachmentReason = null,
        DateTime? when = null)
    {
        logger?.LogInformation("Adding stock entry {Qty} for item {ItemId}", quantityChange, itemId);

        var item = await context.Set<EquipmentItem>().FindAsync(itemId)
            ?? throw new InvalidOperationException($"Equipment item {itemId} not found");

        var entry = new EquipmentStockEntry
        {
            ItemId = itemId,
            QuantityChange = quantityChange,
            Notes = notes,
            CostCents = Math.Max(0, costCents.GetValueOrDefault()),
            NoAttachmentReason = noAttachmentReason,
            When = when ?? DateTime.UtcNow
        };
        context.Set<EquipmentStockEntry>().Add(entry);
        await context.SaveChangesAsync();

        if (entry.CostCents > 0)
        {
            var transaction = new Transaction
            {
                TransactionDate = entry.When,
                Type = TransactionType.EquipmentPurchase,
                Description = $"Stock purchase - {item.Name}",
                IncomeCents = 0,
                ExpenseCents = entry.CostCents,
                Notes = notes
            };

            transaction = await transactions.CreateTransactionAsync(transaction);
            entry.TransactionId = transaction.ID;
            await context.SaveChangesAsync();
        }

        return entry;
    }

    public async Task VoidStockEntryAsync(int entryId, string reason)
    {
        var entry = await context.Set<EquipmentStockEntry>()
            .Include(e => e.Item)
            .FirstOrDefaultAsync(e => e.ID == entryId)
            ?? throw new InvalidOperationException($"Stock entry {entryId} not found");
        if (entry.IsVoided)
            throw new InvalidOperationException($"Stock entry {entryId} is already voided");

        // Check if voiding would make stock negative (meaning items were already sold)
        // Calculate current stock for this item
        var currentStock = await context.Set<EquipmentStockEntry>()
            .Where(e => e.ItemId == entry.ItemId && !e.IsVoided)
            .SumAsync(e => e.QuantityChange);

        // Calculate what stock would be after voiding this entry
        var stockAfterVoid = currentStock - entry.QuantityChange;

        // Check how many units have been sold
        var totalSold = await context.Set<EquipmentSale>()
            .Where(s => s.ItemId == entry.ItemId && !s.IsVoided)
            .SumAsync(s => s.Quantity);

        // If stock after voiding would be less than what's been sold, prevent voiding
        if (stockAfterVoid < totalSold)
        {
            var unitsBlocking = totalSold - stockAfterVoid;
            throw new InvalidOperationException(
                $"Cannot void stock entry: {unitsBlocking} unit(s) from this entry have already been sold. " +
                $"Current stock: {currentStock}, Total sold: {totalSold}, Entry quantity: {entry.QuantityChange}");
        }

        entry.IsVoided = true;
        entry.VoidedReason = reason;
        entry.VoidedAt = DateTime.UtcNow;

        // Void associated transaction if it exists
        if (entry.TransactionId.HasValue)
        {
            await transactions.VoidTransactionAsync(entry.TransactionId.Value, reason);
        }

        await context.SaveChangesAsync();
        logger?.LogInformation("Voided EquipmentStockEntry {EntryId} with reason: {Reason}", entryId, reason);
    }

    // Aggregates
    public async Task<Dictionary<int, int>> GetSoldByItemAsync()
    {
        return await context.Set<EquipmentSale>()
            .Where(s => !s.IsVoided)
            .GroupBy(s => s.ItemId)
            .Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty);
    }

    public async Task<Dictionary<int, int>> GetStockTotalByItemAsync()
    {
        return await context.Set<EquipmentStockEntry>()
            .Where(e => !e.IsVoided)
            .GroupBy(e => e.ItemId)
            .Select(g => new { g.Key, Qty = g.Sum(x => x.QuantityChange) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty);
    }

    public async Task<Dictionary<int, EquipmentFinancialSnapshot>> GetFinancialSnapshotByItemAsync()
    {
        var stockData = await context.Set<EquipmentStockEntry>()
            .Where(e => !e.IsVoided)
            .GroupBy(e => e.ItemId)
            .Select(g => new
            {
                ItemId = g.Key,
                TotalAdded = g.Where(e => e.QuantityChange > 0).Sum(e => e.QuantityChange),
                Adjustments = g.Where(e => e.QuantityChange < 0).Sum(e => e.QuantityChange),
                CostCents = g.Where(e => e.QuantityChange > 0).Sum(e => e.CostCents)
            })
            .ToListAsync();

        var salesData = await context.Set<EquipmentSale>()
            .Where(s => !s.IsVoided)
            .GroupBy(s => s.ItemId)
            .Select(g => new
            {
                ItemId = g.Key,
                Quantity = g.Sum(s => s.Quantity),
                RevenueCents = g.Sum(s => s.Quantity * s.UnitPriceCents)
            })
            .ToListAsync();

        var result = stockData.ToDictionary(
            s => s.ItemId,
            s => new EquipmentFinancialSnapshot
            {
                ItemId = s.ItemId,
                TotalStockAdded = s.TotalAdded,
                StockAdjustmentDelta = s.Adjustments,
                TotalStockCostCents = s.CostCents
            });

        foreach (var sale in salesData)
        {
            if (result.TryGetValue(sale.ItemId, out var snapshot))
            {
                result[sale.ItemId] = snapshot with
                {
                    TotalSold = sale.Quantity,
                    TotalRevenueCents = sale.RevenueCents
                };
            }
            else
            {
                result[sale.ItemId] = new EquipmentFinancialSnapshot
                {
                    ItemId = sale.ItemId,
                    TotalSold = sale.Quantity,
                    TotalRevenueCents = sale.RevenueCents
                };
            }
        }

        return result;
    }
}
