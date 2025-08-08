using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class ClientesViewModel(ClienteService clienteService, SocioService socioService) : INotifyPropertyChanged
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
        // Load only real clientes; socios are managed separately for better UX clarity
        Clientes = await clienteService.GetAllClientesAsync();
    }

    public async Task AddClienteAsync(Cliente cliente)
    {
        await clienteService.AddClienteAsync(cliente);
        await LoadClientesAsync();
    }

    public async Task<(Cliente cliente, bool wasUpdated)> UpdateClienteAsync(Cliente cliente)
    {
        var result = await clienteService.UpdateClienteAsync(cliente);
        await LoadClientesAsync();
        return result;
    }

    public async Task DeleteClienteAsync(int clienteId)
    {
        await clienteService.DeleteClienteAsync(clienteId);
        await LoadClientesAsync();
    }

    public async Task ConvertClienteToSocioAsync(Cliente cliente, Socio socio)
    {
        // Create socio and remove original cliente
        await socioService.AddSocioAsync(socio);
        await clienteService.DeleteClienteAsync(cliente.ID);
        await LoadClientesAsync();
    }

    public async Task<Cliente?> GetClienteByIdAsync(int id)
    {
        return await clienteService.GetClienteByIdAsync(id);
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
