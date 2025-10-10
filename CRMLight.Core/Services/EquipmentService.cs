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
        // Record initial stock entry
        if (item.InitialStock != 0)
        {
            logger?.LogInformation("Recording initial stock {Qty} for item {ItemId}", item.InitialStock, item.ID);
            context.Set<EquipmentStockEntry>().Add(new EquipmentStockEntry
            {
                ItemId = item.ID,
                QuantityChange = item.InitialStock,
                Notes = "Initial stock"
            });
            await context.SaveChangesAsync();
        }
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
        if (existing.Name == item.Name && existing.Sku == item.Sku &&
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
        existing.Sku = item.Sku;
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

    // Attribute definitions
    public async Task<List<string>> GetAttributeDefinitionsAsync() =>
        await context.Set<EquipmentAttributeDefinition>().AsNoTracking().OrderBy(d => d.Name).Select(d => d.Name).ToListAsync();

    public async Task EnsureAttributeDefinitionExistsAsync(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var n = name.Trim();
        var exists = await context.Set<EquipmentAttributeDefinition>().AnyAsync(d => d.Name.ToLower() == n.ToLower());
        if (!exists)
        {
            context.Set<EquipmentAttributeDefinition>().Add(new EquipmentAttributeDefinition { Name = n });
            await context.SaveChangesAsync();
        }
    }

    // Sales
    public async Task<List<EquipmentSale>> GetSalesForItemAsync(int itemId)
    {
        return await context.Set<EquipmentSale>()
            .Where(s => s.ItemId == itemId)
            .Include(s => s.Attributes).ThenInclude(a => a.Definition)
            .Include(s => s.Socio)
            .Include(s => s.Cliente)
            .Include(s => s.Evento)
            .OrderByDescending(s => s.When)
            .ToListAsync();
    }

    public async Task<EquipmentSale> AddSaleAsync(EquipmentSale sale, List<(string Name, string Value)> attributes)
    {
        // Ensure defs
        foreach (var (name, _) in attributes)
        {
            await EnsureAttributeDefinitionExistsAsync(name);
        }
        logger?.LogInformation("Adding sale for item {ItemId} Qty {Qty}", sale.ItemId, sale.Quantity);
        context.Set<EquipmentSale>().Add(sale);
        await context.SaveChangesAsync();

        foreach (var (name, value) in attributes)
        {
            var def = await context.Set<EquipmentAttributeDefinition>().FirstAsync(d => d.Name.ToLower() == name.Trim().ToLower());
            context.Set<EquipmentSaleAttributeValue>().Add(new EquipmentSaleAttributeValue
            {
                SaleId = sale.ID,
                DefinitionId = def.ID,
                Value = value.Trim()
            });
        }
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
                    Description = $"Equipment Sale: {item?.Name ?? "Unknown"} (Qty: {sale.Quantity})",
                    IncomeCents = totalCents,
                    ExpenseCents = 0,
                    EquipmentSaleId = sale.ID,
                    SocioId = sale.SocioId,
                    ClienteId = sale.ClienteId,
                    EventoId = sale.EventoId,
                    Notes = sale.Notes,
                    IsProjected = false,
                    CreatedUtc = DateTime.UtcNow,
                    ModifiedUtc = DateTime.UtcNow
                };
                
                await transactions.CreateTransactionAsync(transaction);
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

    public async Task<List<string>> GetAttributeValueSuggestionsAsync(int itemId, string definitionName)
    {
        var def = await context.Set<EquipmentAttributeDefinition>()
            .FirstOrDefaultAsync(d => d.Name.ToLower() == definitionName.ToLower());
        return def == null
            ? []
            : await context.Set<EquipmentSaleAttributeValue>()
            .Where(a => a.DefinitionId == def.ID && a.Sale.ItemId == itemId)
            .Select(a => a.Value)
            .Distinct()
            .OrderBy(v => v)
            .ToListAsync();
    }

    // Stock entries
    public async Task<List<EquipmentStockEntry>> GetStockEntriesAsync(int itemId)
    {
        return await context.Set<EquipmentStockEntry>()
            .Where(e => e.ItemId == itemId)
            .OrderByDescending(e => e.When)
            .ToListAsync();
    }

    public async Task<EquipmentStockEntry> AddStockEntryAsync(int itemId, int quantityChange, string? notes)
    {
        logger?.LogInformation("Adding stock entry {Qty} for item {ItemId}", quantityChange, itemId);
        var entry = new EquipmentStockEntry { ItemId = itemId, QuantityChange = quantityChange, Notes = notes };
        context.Set<EquipmentStockEntry>().Add(entry);
        await context.SaveChangesAsync();
        return entry;
    }

    // Aggregates
    public async Task<Dictionary<int, int>> GetSoldByItemAsync()
    {
        return await context.Set<EquipmentSale>()
            .GroupBy(s => s.ItemId)
            .Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty);
    }

    public async Task<Dictionary<int, int>> GetStockTotalByItemAsync()
    {
        return await context.Set<EquipmentStockEntry>()
            .GroupBy(e => e.ItemId)
            .Select(g => new { g.Key, Qty = g.Sum(x => x.QuantityChange) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty);
    }
}