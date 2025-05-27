using CRMLight.Models;
using CRMLight.Services;
using System.Collections.ObjectModel;

namespace CRMLight.ViewModels
{
    public class ClientesViewModel(ClienteService clienteService)
    {
        private readonly ClienteService _clienteService = clienteService;
        public ObservableCollection<Cliente> Clientes { get; } = [];

        public async Task LoadClientesAsync()
        {
            Clientes.Clear();
            var clientesList = await _clienteService.GetAllClientesAsync();
            foreach (var cliente in clientesList)
            {
                Clientes.Add(cliente);
            }
        }

        public async Task AddClienteAsync(Cliente newCliente)
        {
            await _clienteService.AddClienteAsync(newCliente);
            Clientes.Add(newCliente);
        }

        public async Task DeleteClienteAsync(int id)
        {
            await _clienteService.DeleteClienteAsync(id);
            var toRemove = Clientes.FirstOrDefault(s => s.ID == id);
            if (toRemove != null) Clientes.Remove(toRemove);
        }
    }
}

