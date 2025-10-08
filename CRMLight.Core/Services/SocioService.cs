using CRMLight.Core.Models;
using CRMLight.Core.Repositories;

namespace CRMLight.Core.Services;

public class SocioService(IGenericRepository<Socio> repository) : CrudService<Socio>(repository)
{
    public Task<List<Socio>> GetAllSociosAsync() => GetAllAsync();

    public Task<Socio?> GetSocioByIdAsync(int id) => GetByIdAsync(id);

    public Task<Socio?> GetSocioByIdUntrackedAsync(int id) => Repo.GetByIdUntrackedAsync(id);

    public Task<Socio> AddSocioAsync(Socio socio) => AddAsync(socio);

    public Task<(Socio socio, bool wasUpdated)> UpdateSocioAsync(Socio socio) => UpdateAsync(socio);

    public Task<Socio?> DeleteSocioAsync(int id) => DeleteAsync(id);
}