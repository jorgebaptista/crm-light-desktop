using CRMLight.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

public class CrudService<T> where T : class
{
    protected readonly IGenericRepository<T> Repo;
    private readonly ILogger<CrudService<T>>? logger;

    public CrudService(IGenericRepository<T> repository, ILogger<CrudService<T>>? logger = null)
    {
        Repo = repository;
        this.logger = logger;
    }

    public async Task<List<T>> GetAllAsync()
    {
        logger?.LogDebug("Fetching all entities of type {EntityType}", typeof(T).Name);
        return await Repo.GetAllAsync();
    }

    public async Task<T?> GetByIdAsync(int id)
    {
        logger?.LogDebug("Fetching {EntityType} with id {Id}", typeof(T).Name, id);
        var entity = await Repo.GetByIdAsync(id);
        if (entity is null)
        {
            logger?.LogWarning("Requested {EntityType} with id {Id} not found", typeof(T).Name, id);
        }
        return entity;
    }

    public async Task<T> AddAsync(T entity)
    {
        logger?.LogInformation("Adding {EntityType}", typeof(T).Name);
        var created = await Repo.CreateAsync(entity);
        var id = GetEntityId(created);
        logger?.LogInformation("Added {EntityType} with id {Id}", typeof(T).Name, id);
        return created;
    }

    public async Task<(T entity, bool wasUpdated)> UpdateAsync(T entity)
    {
        var id = GetEntityId(entity);
        logger?.LogInformation("Updating {EntityType} with id {Id}", typeof(T).Name, id);
        var result = await Repo.UpdateAsync(entity);
        if (!result.wasUpdated)
        {
            logger?.LogWarning("No changes detected while updating {EntityType} with id {Id}", typeof(T).Name, id);
        }
        else
        {
            logger?.LogInformation("Updated {EntityType} with id {Id}", typeof(T).Name, id);
        }
        return result;
    }

    public async Task<T?> DeleteAsync(int id)
    {
        logger?.LogInformation("Deleting {EntityType} with id {Id}", typeof(T).Name, id);
        var removed = await Repo.DeleteAsync(id);
        if (removed is null)
        {
            logger?.LogWarning("Delete request for {EntityType} with id {Id} did not match any record", typeof(T).Name, id);
        }
        else
        {
            logger?.LogInformation("Deleted {EntityType} with id {Id}", typeof(T).Name, id);
        }
        return removed;
    }

    private static object? GetEntityId(T entity)
    {
        var idProp = typeof(T).GetProperty("ID");
        return idProp?.GetValue(entity);
    }
}
