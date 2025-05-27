using CRMLight.Models;
using CRMLight.Repositories;

namespace CRMLight.Services
{
    public class SocioService(IGenericRepository<Socio> repository)
    {
        private readonly IGenericRepository<Socio> _repository = repository;

        public async Task<List<Socio>> GetAllSociosAsync() => await _repository.GetAllAsync();

        public async Task<Socio?> GetSocioByIdAsync(int id) => await _repository.GetByIdAsync(id);

        public async Task AddSocioAsync(Socio socio) => await _repository.CreateAsync(socio);

        public async Task UpdateSocioAsync(Socio socio) => await _repository.UpdateAsync(socio);

        public async Task DeleteSocioAsync(int id) => await _repository.DeleteAsync(id);

        public async Task<bool> SocioExistsAsync(string email) => await _repository.ExistsAsync(s => s.Email == email);
    }
}

