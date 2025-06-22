using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class ClientesViewModel(ClienteService clienteService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private List<Cliente> _clientes = [];

    public List<Cliente> Clientes
    {
        get => _clientes;
        private set
        {
            _clientes = value;
            OnPropertyChanged();
        }
    }

    public async Task LoadClientesAsync()
    {
        Clientes = await clienteService.GetAllClientesAsync();
    }

    public async Task AddClienteAsync(Cliente cliente)
    {
        await clienteService.AddClienteAsync(cliente);
        await LoadClientesAsync();
    }

    public async Task DeleteClienteAsync(int clienteId)
    {
        await clienteService.DeleteClienteAsync(clienteId);
        await LoadClientesAsync();
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}