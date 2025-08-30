using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class BalancoViewModel(BalancoService balancoService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private List<BalancoItem> _balancoItems = [];

    public List<BalancoItem> BalancoItems
    {
        get => _balancoItems;
        private set
        {
            _balancoItems = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TotalReceitas));
            OnPropertyChanged(nameof(TotalDespesas));
            OnPropertyChanged(nameof(SaldoTotal));
        }
    }

    public int TotalReceitas => BalancoItems.Sum(b => b.Receitas);
    public int TotalDespesas => BalancoItems.Sum(b => b.Despesas);
    public int SaldoTotal => TotalReceitas - TotalDespesas;

    public async Task LoadBalancoAsync(int year)
    {
        BalancoItems = await balancoService.GetBalancoAnualAsync(year);
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}