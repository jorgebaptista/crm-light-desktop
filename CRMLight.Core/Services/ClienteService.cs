using CRMLight.Core.Models;
using CRMLight.Core.Repositories;

namespace CRMLight.Core.Services;

public class ClienteService(IGenericRepository<Cliente> repository)
{
    public async Task<List<Cliente>> GetAllClientesAsync() => await repository.GetAllAsync();

    public async Task<Cliente?> GetClienteByIdAsync(int id) => await repository.GetByIdAsync(id);

    public async Task<Cliente> AddClienteAsync(Cliente cliente) => await repository.CreateAsync(cliente);

    public async Task<(Cliente cliente, bool wasUpdated)> UpdateClienteAsync(Cliente cliente) => await repository.UpdateAsync(cliente);

    public async Task<Cliente?> DeleteClienteAsync(int id) => await repository.DeleteAsync(id);
}