using CRMLight.Models;
using CRMLight.Repositories;

namespace CRMLight.Services
{
    public class BalancoEventoService(IGenericRepository<BalancoEvento> repository)
    {
        private readonly IGenericRepository<BalancoEvento> _repository = repository;

        public async Task<List<BalancoEvento>> GetAllBalancoEventosAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<BalancoEvento?> GetBalancoEventoByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<BalancoEvento> AddBalancoEventoAsync(BalancoEvento balancoEvento)
        {
            return await _repository.CreateAsync(balancoEvento);
        }

        public async Task<BalancoEvento> UpdateBalancoEventoAsync(BalancoEvento balancoEvento)
        {
            return await _repository.UpdateAsync(balancoEvento);
        }

        public async Task<BalancoEvento?> DeleteBalancoEventoAsync(int id)
        {
            return await _repository.DeleteAsync(id);
        }
    }
}
