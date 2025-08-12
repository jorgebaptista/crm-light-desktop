using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class SociosViewModel(SocioService socioService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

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

    public void ApplyFilter(int days = 7)
    {
        if (ShowBirthdaysThisWeek)
        {
            SociosFiltered = Socios.Where(s => IsBirthdayWithinDays(s, days)).ToList();
        }
        else
        {
            SociosFiltered = [.. Socios];
        }
    }

    private static bool IsBirthdayWithinDays(Socio socio, int days)
    {
        if (!socio.DataNascimento.HasValue) return false;
        var today = DateTime.Today;
        var next = NextBirthday(socio.DataNascimento.Value, today);
        var delta = (next - today).TotalDays;
        return delta >= 0 && delta <= days;
    }

    private static DateTime NextBirthday(DateTime birthDate, DateTime from)
    {
        var dayInThisYear = Math.Min(birthDate.Day, DateTime.DaysInMonth(from.Year, birthDate.Month));
        var next = new DateTime(from.Year, birthDate.Month, dayInThisYear);
        if (next < from)
        {
            var year = from.Year + 1;
            var dayInNextYear = Math.Min(birthDate.Day, DateTime.DaysInMonth(year, birthDate.Month));
            next = new DateTime(year, birthDate.Month, dayInNextYear);
        }
        return next;
    }
}
