using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class EquipmentViewModel(EquipmentService equipmentService, PersonService personService, EventoService eventoService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public List<EquipmentItem> Items { get; private set; } = [];
    public List<EquipmentSale> Sales { get; private set; } = [];
    public List<EquipmentStockEntry> StockEntries { get; private set; } = [];

    public List<Person> Persons { get; private set; } = [];
    public List<Evento> Eventos { get; private set; } = [];

    private int _currentItemId;
    private Dictionary<int, int> _soldByItem = [];
    private Dictionary<int, int> _stockByItem = [];
    private Dictionary<int, EquipmentFinancialSnapshot> _financialsByItem = [];

    public async Task LoadAsync()
    {
        Items = await equipmentService.GetAllItemsAsync();
        Persons = await personService.GetAllAsync();
        Eventos = await eventoService.GetAllEventosAsync();
        await RefreshAggregatesAsync();
        NotifyAll();
    }

    public async Task LoadSalesAsync(int itemId)
    {
        _currentItemId = itemId;
        Sales = await equipmentService.GetSalesForItemAsync(itemId);
        StockEntries = await equipmentService.GetStockEntriesAsync(itemId);
        OnPropertyChanged(nameof(Sales));
        OnPropertyChanged(nameof(StockEntries));
        OnPropertyChanged(nameof(TotalSold));
        OnPropertyChanged(nameof(StockLeft));
        OnPropertyChanged(nameof(TotalRevenueCents));
        OnPropertyChanged(nameof(TotalPurchaseCostCents));
        OnPropertyChanged(nameof(NetResultCents));
        OnPropertyChanged(nameof(TotalStockAdded));
        OnPropertyChanged(nameof(StockAdjustmentDelta));
    }

    public async Task<EquipmentItem> AddItemAsync(EquipmentItem item)
    {
        var added = await equipmentService.AddItemAsync(item);
        await LoadAsync();
        return added;
    }

    public async Task<(EquipmentItem item, bool wasUpdated)> UpdateItemAsync(EquipmentItem item)
    {
        var res = await equipmentService.UpdateItemAsync(item);
        await LoadAsync();
        return res;
    }

    public async Task DeleteItemAsync(int id)
    {
        await equipmentService.DeleteItemAsync(id);
        await LoadAsync();
    }

    private IEnumerable<EquipmentSale> ActiveSales => Sales.Where(s => !s.IsVoided);

    private IEnumerable<EquipmentStockEntry> ActiveStockEntries => StockEntries.Where(e => !e.IsVoided);

    public int TotalSold => ActiveSales.Sum(s => s.Quantity);

    public int StockLeft
    {
        get
        {
            var totalStock = ActiveStockEntries.Sum(e => e.QuantityChange);
            return totalStock - TotalSold;
        }
    }

    public int TotalRevenueCents => ActiveSales.Sum(s => s.Quantity * s.UnitPriceCents);

    public int TotalPurchaseCostCents => ActiveStockEntries
        .Where(e => e.QuantityChange > 0)
        .Sum(e => e.CostCents);

    public int NetResultCents => TotalRevenueCents - TotalPurchaseCostCents;

    public int TotalStockAdded => ActiveStockEntries
        .Where(e => e.QuantityChange > 0)
        .Sum(e => e.QuantityChange);

    public int StockAdjustmentDelta => ActiveStockEntries
        .Where(e => e.QuantityChange < 0)
        .Sum(e => e.QuantityChange);

    public async Task AddSaleAsync(EquipmentSale sale)
    {
        sale.ItemId = _currentItemId;
        await equipmentService.AddSaleAsync(sale);
        await LoadSalesAsync(_currentItemId);
        await RefreshAggregatesAsync();
        OnPropertyChanged(nameof(TotalSold));
        OnPropertyChanged(nameof(StockLeft));
        OnPropertyChanged(nameof(TotalRevenueCents));
        OnPropertyChanged(nameof(TotalPurchaseCostCents));
        OnPropertyChanged(nameof(NetResultCents));
        NotifyAll();
    }

    public async Task DeleteSaleAsync(int saleId)
    {
        await equipmentService.DeleteSaleAsync(saleId);
        await LoadSalesAsync(_currentItemId);
        await RefreshAggregatesAsync();
        NotifyAll();
    }

    public async Task<EquipmentStockEntry> AddStockAsync(
        int itemId,
        int quantity,
        string? notes,
        int costCents,
        bool skipAttachment,
        string? noAttachmentReason,
        DateTime? when = null)
    {
        var entry = await equipmentService.AddStockEntryAsync(
            itemId,
            quantity,
            notes,
            costCents,
            skipAttachment ? noAttachmentReason : null,
            when);
        await LoadSalesAsync(itemId);
        await RefreshAggregatesAsync();
        NotifyAll();
        return entry;
    }

    public async Task VoidStockEntryAsync(int entryId, string reason)
    {
        await equipmentService.VoidStockEntryAsync(entryId, reason);
        await LoadSalesAsync(_currentItemId);
        await RefreshAggregatesAsync();
        NotifyAll();
    }

    public async Task VoidSaleAsync(int saleId, string reason)
    {
        await equipmentService.VoidSaleAsync(saleId, reason);
        await LoadSalesAsync(_currentItemId);
        await RefreshAggregatesAsync();
        NotifyAll();
    }

    public async Task UpdateSaleReceiptAsync(int saleId, int receiptId)
    {
        await equipmentService.UpdateSaleReceiptAsync(saleId, receiptId);
        await LoadSalesAsync(_currentItemId);
    }

    public int GetStockLeftForItem(int itemId)
    {
        return GetFinancialsForItem(itemId).StockOnHand;
    }

    public EquipmentFinancialSnapshot GetFinancialsForItem(int itemId)
        => _financialsByItem.TryGetValue(itemId, out var snapshot)
            ? snapshot
            : EquipmentFinancialSnapshot.Empty(itemId);

    private void NotifyAll()
    {
        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(Persons));
        OnPropertyChanged(nameof(Eventos));
    }

    private async Task RefreshAggregatesAsync()
    {
        _soldByItem = await equipmentService.GetSoldByItemAsync();
        _stockByItem = await equipmentService.GetStockTotalByItemAsync();
        _financialsByItem = await equipmentService.GetFinancialSnapshotByItemAsync();
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
