using CRMLight.Core.Models;
using CRMLight.Core.Repositories;

namespace CRMLight.Core.Services;

public class SocioService(IGenericRepository<Socio> repository)
{
    public async Task<List<Socio>> GetAllSociosAsync() => await repository.GetAllAsync();

    public async Task<Socio?> GetSocioByIdAsync(int id) => await repository.GetByIdAsync(id);

    public async Task<Socio> AddSocioAsync(Socio socio) => await repository.CreateAsync(socio);

    public async Task<(Socio socio, bool wasUpdated)> UpdateSocioAsync(Socio socio) => await repository.UpdateAsync(socio);

    public async Task<Socio?> DeleteSocioAsync(int id) => await repository.DeleteAsync(id);
}