using CRMLight.Core.Services;
using CRMLight.Core.Models;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class HomeViewModel(SocioService socioService, EventoService eventoService) : INotifyPropertyChanged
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

    private List<Socio> _aniversariantesHoje = [];
    public List<Socio> AniversariantesHoje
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
            // Get real member count
            var allSocios = await socioService.GetAllSociosAsync();
            MembrosAtivos = allSocios.Count;

            // Birthdays today
            var today = DateTime.Today;
            AniversariantesHoje = [.. allSocios.Where(s => s.DataNascimento.HasValue &&
                                                           s.DataNascimento.Value.Month == today.Month &&
                                                           s.DataNascimento.Value.Day == today.Day)];

            // Upcoming birthdays in next 7 days (excluding today)
            ProximosAniversarios = [.. allSocios
                .Where(s => s.DataNascimento.HasValue)
                .Select(s => new { Socio = s, Next = NextBirthday(s.DataNascimento!.Value, today) })
                .Where(x => x.Next > today && (x.Next - today).TotalDays <= 7)
                .Select(x => new UpcomingBirthday
                {
                    Id = x.Socio.ID,
                    NomeCompleto = x.Socio.NomeCompleto,
                    Data = x.Next,
                    DaysUntil = (x.Next - today).Days
                })
                .OrderBy(x => x.DaysUntil)];

            // Get events this month
            var allEventos = await eventoService.GetAllEventosAsync();
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;
            EventosEsteMes = allEventos.Count(e => e.DataEvento.Month == currentMonth && e.DataEvento.Year == currentYear);

            // Calculate financial data based on member quotas
            var totalQuotas = allSocios
                .Where(s => s.ValorQuotas.HasValue)
                .Sum(s => s.ValorQuotas!.Value);

            // Convert from cents to euros
            SaldoAtual = totalQuotas / 100.0m;

            // Calculate this month's income (simplified - quotas for active members)
            EntradasEsteMes = allSocios
                .Where(s => s.ValorQuotas.HasValue && s.DataVencimentoQuotas >= DateTime.Now.AddDays(-30))
                .Sum(s => s.ValorQuotas!.Value) / 100.0m;

            // Mock expenses (you can connect to real expense tracking later)
            DespesasEsteMes = EntradasEsteMes * 0.35m; // 35% of income as expenses

            // Simple growth calculation (compare to last month)
            var lastMonthEvents = allEventos.Count(e => e.DataEvento.Month == (currentMonth == 1 ? 12 : currentMonth - 1));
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

    private static DateTime NextBirthday(DateTime birthDate, DateTime from)
    {
        // Handle Feb 29 birthdays on non-leap years by clamping to last day of month
        var dayInThisYear = Math.Min(birthDate.Day, DateTime.DaysInMonth(from.Year, birthDate.Month));
        var next = new DateTime(from.Year, birthDate.Month, dayInThisYear);
        if (next <= from)
        {
            var year = from.Year + 1;
            var dayInNextYear = Math.Min(birthDate.Day, DateTime.DaysInMonth(year, birthDate.Month));
            next = new DateTime(year, birthDate.Month, dayInNextYear);
        }
        return next;
    }
}

public class UpcomingBirthday
{
    public int Id { get; set; }
    public string NomeCompleto { get; set; } = string.Empty;
    public DateTime Data { get; set; }
    public int DaysUntil { get; set; }
}
