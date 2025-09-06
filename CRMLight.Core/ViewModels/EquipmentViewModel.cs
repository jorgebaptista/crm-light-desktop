using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class EquipmentViewModel(EquipmentService equipmentService, SocioService socioService, ClienteService clienteService, EventoService eventoService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public List<EquipmentItem> Items { get; private set; } = [];
    public List<EquipmentSale> Sales { get; private set; } = [];
    public List<EquipmentStockEntry> StockEntries { get; private set; } = [];

    public List<string> AttributeDefinitions { get; private set; } = [];
    public List<Socio> Socios { get; private set; } = [];
    public List<Cliente> Clientes { get; private set; } = [];
    public List<Evento> Eventos { get; private set; } = [];

    private int _currentItemId;
    private Dictionary<int, int> _soldByItem = [];
    private Dictionary<int, int> _stockByItem = [];

    public async Task LoadAsync()
    {
        Items = await equipmentService.GetAllItemsAsync();
        AttributeDefinitions = await equipmentService.GetAttributeDefinitionsAsync();
        Socios = await socioService.GetAllSociosAsync();
        Clientes = await clienteService.GetAllClientesAsync();
        Eventos = await eventoService.GetAllEventosAsync();
        _soldByItem = await equipmentService.GetSoldByItemAsync();
        _stockByItem = await equipmentService.GetStockTotalByItemAsync();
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
        OnPropertyChanged(nameof(AttributeTotals));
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

    public int TotalSold => Sales.Sum(s => s.Quantity);

    public int StockLeft
    {
        get
        {
            var totalStock = StockEntries.Sum(e => e.QuantityChange);
            return totalStock - TotalSold;
        }
    }

    public int TotalRevenueCents => Sales.Sum(s => s.Quantity * s.UnitPriceCents);

    public Dictionary<string, Dictionary<string, int>> AttributeTotals
    {
        get
        {
            var dict = new Dictionary<string, Dictionary<string, int>>();
            foreach (var sale in Sales)
            {
                foreach (var attr in sale.Attributes)
                {
                    var defName = attr.Definition.Name;
                    if (!dict.TryGetValue(defName, out var inner))
                    {
                        inner = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        dict[defName] = inner;
                    }
                    if (!inner.ContainsKey(attr.Value)) inner[attr.Value] = 0;
                    inner[attr.Value] += sale.Quantity;
                }
            }
            return dict;
        }
    }

    public async Task EnsureDefinitionExistsAsync(string? name) => await equipmentService.EnsureAttributeDefinitionExistsAsync(name);

    public async Task<List<string>> GetValueSuggestionsAsync(string definitionName) => await equipmentService.GetAttributeValueSuggestionsAsync(_currentItemId, definitionName);

    public async Task AddSaleAsync(EquipmentSale sale, List<(string Name, string Value)> attributes)
    {
        sale.ItemId = _currentItemId;
        await equipmentService.AddSaleAsync(sale, attributes);
        await LoadSalesAsync(_currentItemId);
        // refresh aggregates used by list view
        _soldByItem = await equipmentService.GetSoldByItemAsync();
        _stockByItem = await equipmentService.GetStockTotalByItemAsync();
        // Update defs in case new was added
        AttributeDefinitions = await equipmentService.GetAttributeDefinitionsAsync();
        OnPropertyChanged(nameof(AttributeDefinitions));
        OnPropertyChanged(nameof(TotalSold));
        OnPropertyChanged(nameof(StockLeft));
        OnPropertyChanged(nameof(TotalRevenueCents));
        OnPropertyChanged(nameof(AttributeTotals));
        NotifyAll();
    }

    public async Task DeleteSaleAsync(int saleId)
    {
        await equipmentService.DeleteSaleAsync(saleId);
        await LoadSalesAsync(_currentItemId);
        // refresh aggregates used by list view
        _soldByItem = await equipmentService.GetSoldByItemAsync();
        _stockByItem = await equipmentService.GetStockTotalByItemAsync();
        NotifyAll();
    }

    public async Task AddStockAsync(int itemId, int quantity, string? notes)
    {
        await equipmentService.AddStockEntryAsync(itemId, quantity, notes);
        await LoadSalesAsync(itemId);
        // refresh aggregates
        _soldByItem = await equipmentService.GetSoldByItemAsync();
        _stockByItem = await equipmentService.GetStockTotalByItemAsync();
        NotifyAll();
    }

    public int GetStockLeftForItem(int itemId)
    {
        _soldByItem.TryGetValue(itemId, out var sold);
        _stockByItem.TryGetValue(itemId, out var stock);
        return stock - sold;
    }

    private void NotifyAll()
    {
        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(AttributeDefinitions));
        OnPropertyChanged(nameof(Socios));
        OnPropertyChanged(nameof(Clientes));
        OnPropertyChanged(nameof(Eventos));
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
