using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class EventosViewModel(EventoService eventoService) : INotifyPropertyChanged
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

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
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

    // Participant management
    private readonly Dictionary<int, List<EventoPerson>> _participantsByEvento = [];

    public async Task LoadParticipantsAsync(int eventoId)
    {
        var participants = await eventoService.GetPersonParticipantsWithDetailsAsync(eventoId);
        _participantsByEvento[eventoId] = participants;
    }

    public async Task EnsureParticipantsLoadedAsync(int eventoId)
    {
        if (!_participantsByEvento.ContainsKey(eventoId))
        {
            await LoadParticipantsAsync(eventoId);
        }
    }

    public List<EventoPerson> GetParticipantsFor(int eventoId)
        => _participantsByEvento.TryGetValue(eventoId, out var list) ? list : [];

    // Event finances
    private readonly Dictionary<int, EventFinanceSummary> _financesByEvento = [];

    public async Task LoadEventFinancesAsync(int eventoId)
    {
        var finances = await eventoService.GetEventFinancesAsync(eventoId);
        _financesByEvento[eventoId] = finances;
    }

    public async Task EnsureFinancesLoadedAsync(int eventoId)
    {
        if (!_financesByEvento.ContainsKey(eventoId))
        {
            await LoadEventFinancesAsync(eventoId);
        }
    }

    public EventFinanceSummary GetFinancesFor(int eventoId)
        => _financesByEvento.TryGetValue(eventoId, out var summary) ? summary : new EventFinanceSummary();

    // Event transactions (for display)
    private readonly Dictionary<int, List<EventTransactionDisplay>> _transactionsByEvento = [];

    public async Task LoadEventTransactionsAsync(int eventoId)
    {
        var transactions = await eventoService.GetEventTransactionsAsync(eventoId);
        _transactionsByEvento[eventoId] = transactions;
    }

    public async Task EnsureTransactionsLoadedAsync(int eventoId)
    {
        if (!_transactionsByEvento.ContainsKey(eventoId))
        {
            await LoadEventTransactionsAsync(eventoId);
        }
    }

    public List<EventTransactionDisplay> GetTransactionsFor(int eventoId)
        => _transactionsByEvento.TryGetValue(eventoId, out var list) ? list : [];
}