using CRMLight.Core.Repositories;

namespace CRMLight.Core.Services;

public class CrudService<T>(IGenericRepository<T> repository) where T : class
{
    protected readonly IGenericRepository<T> Repo = repository;

    public Task<List<T>> GetAllAsync() => Repo.GetAllAsync();

    public Task<T?> GetByIdAsync(int id) => Repo.GetByIdAsync(id);

    public Task<T> AddAsync(T entity) => Repo.CreateAsync(entity);

    public Task<(T entity, bool wasUpdated)> UpdateAsync(T entity) => Repo.UpdateAsync(entity);

    public Task<T?> DeleteAsync(int id) => Repo.DeleteAsync(id);
}