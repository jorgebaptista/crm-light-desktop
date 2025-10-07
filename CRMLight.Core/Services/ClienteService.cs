using CRMLight.Core.Models;
using CRMLight.Core.Repositories;

namespace CRMLight.Core.Services;

public class ClienteService(IGenericRepository<Cliente> repository) : CrudService<Cliente>(repository)
{
    public Task<List<Cliente>> GetAllClientesAsync() => GetAllAsync();

    public Task<Cliente?> GetClienteByIdAsync(int id) => GetByIdAsync(id);

    public Task<Cliente> AddClienteAsync(Cliente cliente) => AddAsync(cliente);

    public Task<(Cliente cliente, bool wasUpdated)> UpdateClienteAsync(Cliente cliente) => UpdateAsync(cliente);

    public Task<Cliente?> DeleteClienteAsync(int id) => DeleteAsync(id);
}
