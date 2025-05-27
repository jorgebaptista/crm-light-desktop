using CRMLight.Models;
using CRMLight.Repositories;
using System.Linq.Expressions;

namespace CRMLight.Services
{
    public class ClienteService(IGenericRepository<Cliente> repository)
    {
        private readonly IGenericRepository<Cliente> _repository = repository;

        public async Task<List<Cliente>> GetAllClientesAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<Cliente?> GetClienteByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Cliente> AddClienteAsync(Cliente cliente)
        {
            return await _repository.CreateAsync(cliente);
        }

        public async Task<Cliente> UpdateClienteAsync(Cliente cliente)
        {
            return await _repository.UpdateAsync(cliente);
        }

        public async Task<Cliente?> DeleteClienteAsync(int id)
        {
            return await _repository.DeleteAsync(id);
        }

        public async Task<bool> ClienteExistsAsync(Expression<Func<Cliente, bool>> predicate)
        {
            return await _repository.ExistsAsync(predicate);
        }
    }
}

