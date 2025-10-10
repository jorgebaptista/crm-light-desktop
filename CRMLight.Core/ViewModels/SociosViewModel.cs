using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class SociosViewModel(SocioService socioService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public static Func<DateTime> TodayProvider { get; set; } = () => DateTime.Today;

    private List<Socio> _socios = [];

    public List<Socio> Socios
    {
        get => _socios;
        private set
        {
            _socios = value;
            OnPropertyChanged();
        }
    }

    private List<Socio> _sociosFiltered = [];

    public List<Socio> SociosFiltered
    {
        get => _sociosFiltered;
        private set
        {
            _sociosFiltered = value;
            OnPropertyChanged();
        }
    }

    private bool _showBirthdaysThisWeek = false;

    public bool ShowBirthdaysThisWeek
    {
        get => _showBirthdaysThisWeek;
        set
        {
            if (_showBirthdaysThisWeek == value) return;
            _showBirthdaysThisWeek = value;
            OnPropertyChanged();
        }
    }

    public async Task LoadSociosAsync()
    {
        Socios = await socioService.GetAllSociosAsync();
        ApplyFilter();
    }

    public async Task AddSocioAsync(Socio socio)
    {
        await socioService.AddSocioAsync(socio);
        await LoadSociosAsync();
    }

    public async Task<(Socio socio, bool wasUpdated)> UpdateSocioAsync(Socio socio)
    {
        var result = await socioService.UpdateSocioAsync(socio);
        await LoadSociosAsync();
        return result;
    }

    public async Task DeleteSocioAsync(int socioId)
    {
        await socioService.DeleteSocioAsync(socioId);
        await LoadSociosAsync();
    }

    public async Task<Socio?> GetSocioByIdAsync(int id)
    {
        return await socioService.GetSocioByIdAsync(id);
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void ApplyFilter()
    {
        var today = TodayProvider();
        SociosFiltered = ShowBirthdaysThisWeek
            ? [.. Socios.Where(s => s.DataNascimento.HasValue &&
                CRMLight.Core.Utils.DateUtils.IsBirthdayInCurrentWeek(s.DataNascimento!.Value, today))]
            : [.. Socios];
    }
}
