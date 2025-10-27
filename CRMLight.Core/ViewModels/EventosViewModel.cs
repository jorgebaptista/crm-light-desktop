using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class EventosViewModel(EventoService eventoService, SocioService socioService, ClienteService clienteService) : INotifyPropertyChanged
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
    private readonly Dictionary<int, List<SocioSelection>> _sociosByEvento = [];

    private readonly Dictionary<int, List<ClienteSelection>> _clientesByEvento = [];

    // For participants modal (current event)
    public List<SocioSelection> SociosList { get; private set; } = [];

    public List<ClienteSelection> ClientesList { get; private set; } = [];

    private int _currentEventoId;

    // Lancamentos per event (incomes/expenses)
    private readonly Dictionary<int, List<CRMLight.Core.Models.EventoLancamento>> _lancByEvento = [];

    // Event types list for autocomplete/select
    public List<string> EventoTipos { get; private set; } = [];

    public async Task LoadEventosAsync()
    {
        var list = await eventoService.GetAllEventosAsync();
        // Show latest events first by default (higher ID first)
        Eventos = [.. list.OrderByDescending(e => e.ID)];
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
        return (socios * precoSocio) + (clientes * precoCliente);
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

    public async Task AddLancamentoAsync(int eventoId, string nome, string? detalhes, int receitaCents, int despesaCents, DateTime dataLancamento)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException("Lancamento name cannot be null or empty.", nameof(nome));
        }

        var lanc = new CRMLight.Core.Models.EventoLancamento
        {
            EventoId = eventoId,
            Nome = nome,
            Detalhes = detalhes,
            Receita = Math.Max(0, receitaCents),
            Despesa = Math.Max(0, despesaCents),
            DataLancamento = dataLancamento.Date
        };
        await eventoService.AddLancamentoAsync(lanc);
        await LoadLancamentosAsync(eventoId);
    }

    public async Task DeleteLancamentoAsync(int eventoId, int lancamentoId)
    {
        await eventoService.DeleteLancamentoAsync(lancamentoId);
        await LoadLancamentosAsync(eventoId);
    }

    public async Task VoidLancamentoAsync(int eventoId, int lancamentoId, string reason)
    {
        await eventoService.VoidLancamentoAsync(lancamentoId, reason);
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

    public async Task RefreshParticipantDataAsync()
    {
        _sociosByEvento.Clear();
        _clientesByEvento.Clear();

        if (_currentEventoId > 0)
        {
            await LoadParticipantsAsync(_currentEventoId);
        }

        OnPropertyChanged(string.Empty);
    }

    public async Task RefreshEventParticipantsAsync(int eventoId)
    {
        if (_sociosByEvento.ContainsKey(eventoId) || _clientesByEvento.ContainsKey(eventoId))
        {
            await LoadParticipantsAsync(eventoId);
            OnPropertyChanged(string.Empty);
        }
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