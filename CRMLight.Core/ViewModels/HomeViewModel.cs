using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class HomeViewModel(PersonService personService, EventoService eventoService, TransactionService transactionService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private int _membrosAtivos;

    public int MembrosAtivos
    {
        get => _membrosAtivos;
        private set
        {
            _membrosAtivos = value;
            OnPropertyChanged();
        }
    }

    private int _eventosEsteMes;

    public int EventosEsteMes
    {
        get => _eventosEsteMes;
        private set
        {
            _eventosEsteMes = value;
            OnPropertyChanged();
        }
    }

    private decimal _saldoAtual;

    public decimal SaldoAtual
    {
        get => _saldoAtual;
        private set
        {
            _saldoAtual = value;
            OnPropertyChanged();
        }
    }

    private decimal _crescimentoPercentual;

    public decimal CrescimentoPercentual
    {
        get => _crescimentoPercentual;
        private set
        {
            _crescimentoPercentual = value;
            OnPropertyChanged();
        }
    }

    private decimal _entradasEsteMes;

    public decimal EntradasEsteMes
    {
        get => _entradasEsteMes;
        private set
        {
            _entradasEsteMes = value;
            OnPropertyChanged();
        }
    }

    private decimal _despesasEsteMes;

    public decimal DespesasEsteMes
    {
        get => _despesasEsteMes;
        private set
        {
            _despesasEsteMes = value;
            OnPropertyChanged();
        }
    }

    private List<DashboardTransaction> _recentTransactions = [];

    public List<DashboardTransaction> RecentTransactions
    {
        get => _recentTransactions;
        private set
        {
            _recentTransactions = value;
            OnPropertyChanged();
        }
    }

    private List<DashboardEventSummary> _upcomingEvents = [];

    public List<DashboardEventSummary> UpcomingEvents
    {
        get => _upcomingEvents;
        private set
        {
            _upcomingEvents = value;
            OnPropertyChanged();
        }
    }

    private bool _isLoading;

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            _isLoading = value;
            OnPropertyChanged();
        }
    }

    private List<Person> _aniversariantesHoje = [];

    public List<Person> AniversariantesHoje
    {
        get => _aniversariantesHoje;
        private set
        {
            _aniversariantesHoje = value;
            OnPropertyChanged();
        }
    }

    private List<UpcomingBirthday> _proximosAniversarios = [];

    public List<UpcomingBirthday> ProximosAniversarios
    {
        get => _proximosAniversarios;
        private set
        {
            _proximosAniversarios = value;
            OnPropertyChanged();
        }
    }

    public async Task LoadDashboardDataAsync()
    {
        IsLoading = true;

        try
        {
            // Get real member count (only active Socios)
            var allPersons = await personService.GetAllAsync();
            var activeMembers = allPersons.Where(p => p.Status == PersonStatus.Socio).ToList();
            MembrosAtivos = activeMembers.Count;

            // Birthdays today (all persons with birthdays, not just Socios)
            var today = DateTime.Today;
            AniversariantesHoje = [.. allPersons.Where(p => p.DataNascimento.HasValue &&
                                                            p.DataNascimento.Value.Month == today.Month &&
                                                            p.DataNascimento.Value.Day == today.Day)];

            // Upcoming birthdays in next 7 days (excluding today)
            ProximosAniversarios = [.. allPersons
                .Where(p => p.DataNascimento.HasValue)
                .Select(p => new { Person = p, Next = CRMLight.Core.Utils.DateUtils.NextBirthday(p.DataNascimento!.Value, today) })
                .Where(x => x.Next > today && (x.Next - today).TotalDays <= 7)
                .Select(x => new UpcomingBirthday
                {
                    Id = x.Person.ID,
                    NomeCompleto = x.Person.NomeCompleto,
                    Data = x.Next,
                    DaysUntil = (x.Next - today).Days
                })
                .OrderBy(x => x.DaysUntil)];

            // Get events this month
            var allEventos = await eventoService.GetAllEventosAsync();
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;
            EventosEsteMes = allEventos.Count(e => e.DataEvento.Month == currentMonth && e.DataEvento.Year == currentYear);

            var monthStart = new DateTime(currentYear, currentMonth, 1);
            var monthEnd = monthStart.AddMonths(1).AddTicks(-1);
            var monthlyTransactions = await transactionService.GetTransactionsByDateRangeAsync(monthStart, monthEnd);

            EntradasEsteMes = monthlyTransactions.Sum(t => t.IncomeCents) / 100.0m;
            DespesasEsteMes = monthlyTransactions.Sum(t => t.ExpenseCents) / 100.0m;

            var netBalanceCents = await transactionService.GetNetBalanceAsync();
            SaldoAtual = netBalanceCents / 100.0m;

            // Get the 6 most recent transactions regardless of month
            var recentTransactions = await transactionService.GetRecentTransactionsAsync(6);
            RecentTransactions = recentTransactions
                .Select(t =>
                {
                    var net = t.IncomeCents - t.ExpenseCents;
                    return new DashboardTransaction
                    {
                        TransactionId = t.ID,
                        Description = string.IsNullOrWhiteSpace(t.Description) ? t.Type.ToString() : t.Description,
                        PersonName = t.Person?.NomeCompleto,
                        EventName = t.Evento?.NomeEvento ?? t.EventoLancamento?.Evento?.NomeEvento,
                        Date = t.TransactionDate,
                        NetAmountCents = net,
                        TransactionType = t.Type
                    };
                })
                .ToList();

            UpcomingEvents = allEventos
                .Where(e => e.DataEvento.Date >= today)
                .OrderBy(e => e.DataEvento)
                .ThenBy(e => e.ID)
                .Take(4)
                .Select(e => new DashboardEventSummary
                {
                    EventoId = e.ID,
                    Nome = e.NomeEvento,
                    Tipo = e.TipoEvento,
                    Data = e.DataEvento,
                    Local = null
                })
                .ToList();

            var lastMonth = currentMonth == 1 ? 12 : currentMonth - 1;
            var lastMonthYear = currentMonth == 1 ? currentYear - 1 : currentYear;
            var lastMonthEvents = allEventos.Count(e => e.DataEvento.Month == lastMonth && e.DataEvento.Year == lastMonthYear);
            CrescimentoPercentual = lastMonthEvents > 0
                ? (EventosEsteMes - lastMonthEvents) / (decimal)lastMonthEvents * 100
                : 0;
        }
        catch (Exception)
        {
            // Fallback to safe defaults if there's an error
            MembrosAtivos = 0;
            EventosEsteMes = 0;
            SaldoAtual = 0;
            CrescimentoPercentual = 0;
            EntradasEsteMes = 0;
            DespesasEsteMes = 0;
            RecentTransactions = [];
            UpcomingEvents = [];
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    // NextBirthday helper moved to CRMLight.Core.Utils.DateUtils
}

public class UpcomingBirthday
{
    public int Id { get; set; }
    public string NomeCompleto { get; set; } = string.Empty;
    public DateTime Data { get; set; }
    public int DaysUntil { get; set; }
}

public class DashboardTransaction
{
    public int TransactionId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? PersonName { get; set; }
    public string? EventName { get; set; }
    public DateTime Date { get; set; }
    public int NetAmountCents { get; set; }
    public TransactionType TransactionType { get; set; }
    public bool IsIncome => NetAmountCents >= 0;
}

public class DashboardEventSummary
{
    public int EventoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Tipo { get; set; }
    public DateTime Data { get; set; }
    public string? Local { get; set; }
}