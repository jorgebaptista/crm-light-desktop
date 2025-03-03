using CRMLight.Models;
using CRMLight.Repositories;

namespace CRMLight.Services
{
    public class BalancoAnualService(IGenericRepository<BalancoAnual> repository)
    {
        private readonly IGenericRepository<BalancoAnual> _repository = repository;

        public async Task<List<BalancoAnual>> GetAllBalancoAnuaisAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<BalancoAnual?> GetBalancoAnualByAnoAsync(int ano)
        {
            // The primary key for BalancoAnual is "Ano"
            return await _repository.GetByIdAsync(ano);
        }

        public async Task<BalancoAnual> AddBalancoAnualAsync(BalancoAnual balancoAnual)
        {
            return await _repository.CreateAsync(balancoAnual);
        }

        public async Task<BalancoAnual> UpdateBalancoAnualAsync(BalancoAnual balancoAnual)
        {
            return await _repository.UpdateAsync(balancoAnual);
        }

        public async Task<BalancoAnual?> DeleteBalancoAnualAsync(int ano)
        {
            return await _repository.DeleteAsync(ano);
        }
    }
}
