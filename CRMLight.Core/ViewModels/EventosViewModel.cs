using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class EventosViewModel(EventoService eventoService, SocioService socioService, ClienteService clienteService, EquipmentService equipmentService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private List<Evento> _eventos = [];

    public List<Evento> Eventos
    {
        get => _eventos;
        private set
        {
            _eventos = value;
            OnPropertyChanged();
        }
    }

    // Participants cache per event for richer UI
    private readonly Dictionary<int, List<SocioSelection>> _sociosByEvento = new();
    private readonly Dictionary<int, List<ClienteSelection>> _clientesByEvento = new();

    // For participants modal (current event)
    public List<SocioSelection> SociosList { get; private set; } = [];
    public List<ClienteSelection> ClientesList { get; private set; } = [];

    private int _currentEventoId;

    // Lancamentos per event (incomes/expenses)
    private readonly Dictionary<int, List<CRMLight.Core.Models.EventoLancamento>> _lancByEvento = new();
    public List<CRMLight.Core.Models.EquipmentItem> EquipmentItems { get; private set; } = [];
    public List<string> EquipmentAttributeDefinitions { get; private set; } = [];
    public List<Socio> AllSocios { get; private set; } = [];
    public List<Cliente> AllClientes { get; private set; } = [];

    // Event types list for autocomplete/select
    public List<string> EventoTipos { get; private set; } = [];

    public async Task LoadEventosAsync()
    {
        Eventos = await eventoService.GetAllEventosAsync();
    }

    public async Task AddEventoAsync(Evento evento)
    {
        await eventoService.AddEventoAsync(evento);
        await LoadEventosAsync();
    }

    public async Task<(Evento evento, bool wasUpdated)> UpdateEventoAsync(Evento evento)
    {
        var result = await eventoService.UpdateEventoAsync(evento);
        await LoadEventosAsync();
        return result;
    }

    public async Task DeleteEventoAsync(int eventoId)
    {
        await eventoService.DeleteEventoAsync(eventoId);
        await LoadEventosAsync();
    }

    public async Task<Evento?> GetEventoByIdAsync(int id)
    {
        return await eventoService.GetEventoByIdAsync(id);
    }

    public async Task LoadParticipantsAsync(int eventoId)
    {
        _currentEventoId = eventoId;

        var allSocios = await socioService.GetAllSociosAsync();
        var allClientes = await clienteService.GetAllClientesAsync();
        AllSocios = allSocios;
        AllClientes = allClientes;

        var eventoSocios = await eventoService.GetSociosForEventoAsync(eventoId);
        var eventoClientes = await eventoService.GetClientesForEventoAsync(eventoId);

        SociosList = [.. allSocios.Select(s => new SocioSelection
        {
            ID = s.ID,
            NomeCompleto = s.NomeCompleto,
            IsSelected = eventoSocios.Any(es => es.ID == s.ID)
        })];

        _sociosByEvento[eventoId] = [.. SociosList];

        ClientesList = [.. allClientes.Select(c => new ClienteSelection
        {
            ID = c.ID,
            NomeCompleto = c.NomeCompleto,
            IsSelected = eventoClientes.Any(ec => ec.ID == c.ID)
        })];

        _clientesByEvento[eventoId] = [.. ClientesList];
    }

    public async Task SaveParticipantsAsync()
    {
        // Remove all existing participants
        var existingSocios = await eventoService.GetSociosForEventoAsync(_currentEventoId);
        var existingClientes = await eventoService.GetClientesForEventoAsync(_currentEventoId);

        foreach (var socio in existingSocios)
        {
            await eventoService.RemoveSocioFromEventoAsync(_currentEventoId, socio.ID);
        }

        foreach (var cliente in existingClientes)
        {
            await eventoService.RemoveClienteFromEventoAsync(_currentEventoId, cliente.ID);
        }

        // Add selected participants
        foreach (var socio in SociosList.Where(s => s.IsSelected))
        {
            await eventoService.AddSocioToEventoAsync(_currentEventoId, socio.ID);
        }

        foreach (var cliente in ClientesList.Where(c => c.IsSelected))
        {
            await eventoService.AddClienteToEventoAsync(_currentEventoId, cliente.ID);
        }

        // Refresh cache for current event
        _sociosByEvento[_currentEventoId] = [.. SociosList];
        _clientesByEvento[_currentEventoId] = [.. ClientesList];
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public List<SocioSelection> GetSociosFor(int eventoId)
        => _sociosByEvento.TryGetValue(eventoId, out var list) ? list : [];

    public List<ClienteSelection> GetClientesFor(int eventoId)
        => _clientesByEvento.TryGetValue(eventoId, out var list) ? list : [];

    public int GetParticipantsRevenueCents(int eventoId, int precoSocio, int precoCliente)
    {
        var socios = GetSociosFor(eventoId).Count(s => s.IsSelected);
        var clientes = GetClientesFor(eventoId).Count(c => c.IsSelected);
        return socios * precoSocio + clientes * precoCliente;
    }

    public async Task EnsureParticipantsLoadedAsync(int eventoId)
    {
        if (!_sociosByEvento.ContainsKey(eventoId) || !_clientesByEvento.ContainsKey(eventoId))
        {
            await LoadParticipantsAsync(eventoId);
        }
    }

    public async Task LoadLancamentosAsync(int eventoId)
    {
        var lanc = await eventoService.GetLancamentosAsync(eventoId);
        _lancByEvento[eventoId] = lanc;
    }

    public List<CRMLight.Core.Models.EventoLancamento> GetLancamentosFor(int eventoId)
        => _lancByEvento.TryGetValue(eventoId, out var list) ? list : [];

    public async Task AddLancamentoAsync(int eventoId, string nome, string? detalhes, int receitaCents, int despesaCents)
    {
        var lanc = new CRMLight.Core.Models.EventoLancamento
        {
            EventoId = eventoId,
            Nome = nome,
            Detalhes = detalhes,
            Receita = Math.Max(0, receitaCents),
            Despesa = Math.Max(0, despesaCents)
        };
        await eventoService.AddLancamentoAsync(lanc);
        await LoadLancamentosAsync(eventoId);
    }

    public async Task DeleteLancamentoAsync(int eventoId, int lancamentoId)
    {
        await eventoService.DeleteLancamentoAsync(lancamentoId);
        await LoadLancamentosAsync(eventoId);
    }

    public int GetLancamentosReceitaCents(int eventoId) => GetLancamentosFor(eventoId).Sum(l => l.Receita);
    public int GetLancamentosDespesaCents(int eventoId) => GetLancamentosFor(eventoId).Sum(l => l.Despesa);

    public async Task LoadEventoTiposAsync()
    {
        EventoTipos = await eventoService.GetAllEventoTiposAsync();
        OnPropertyChanged(nameof(EventoTipos));
    }

    public Task EnsureEventoTipoExistsAsync(string? nome) => eventoService.EnsureEventoTipoExistsAsync(nome);

    // Equipment integration
    public async Task LoadEquipmentAsync()
    {
        EquipmentItems = await equipmentService.GetAllItemsAsync();
        EquipmentAttributeDefinitions = await equipmentService.GetAttributeDefinitionsAsync();
        OnPropertyChanged(nameof(EquipmentItems));
        OnPropertyChanged(nameof(EquipmentAttributeDefinitions));
    }

    public Task<List<string>> GetEquipmentAttributeValueSuggestionsAsync(int eventoId, string defName)
        => equipmentService.GetAttributeValueSuggestionsAsync(0, defName); // global suggestions, item-agnostic here

    public async Task AddEquipmentSaleForEventAsync(int eventoId, int itemId, string buyerType, int? socioId, int? clienteId, int quantity, int unitPriceCents, string? notes, List<(string Name, string Value)> attributes)
    {
        var sale = new CRMLight.Core.Models.EquipmentSale
        {
            ItemId = itemId,
            Quantity = quantity,
            UnitPriceCents = unitPriceCents,
            Notes = notes,
            SocioId = buyerType == "socio" ? socioId : null,
            ClienteId = buyerType == "cliente" ? clienteId : null,
            EventoId = eventoId
        };
        await equipmentService.AddSaleAsync(sale, attributes);

        var item = EquipmentItems.FirstOrDefault(i => i.ID == itemId);
        var nome = item != null ? $"Venda - {item.Name}" : "Venda Equipamento";
        var receita = quantity * unitPriceCents;
        await eventoService.AddLancamentoAsync(new CRMLight.Core.Models.EventoLancamento {
            EventoId = eventoId,
            Nome = nome,
            Receita = receita,
            Despesa = 0
        });

        await LoadLancamentosAsync(eventoId);
    }
}

public class SocioSelection
{
    public int ID { get; set; }
    public string NomeCompleto { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
}

public class ClienteSelection
{
    public int ID { get; set; }
    public string NomeCompleto { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
}
