using System.Linq.Expressions;

namespace CRMLight.Core.Repositories
{
    public interface IGenericRepository<T> where T : class
    {
        Task<List<T>> GetAllAsync();

        Task<T?> GetByIdAsync(int id);

        Task<T?> GetByIdUntrackedAsync(int id);

        Task<T> CreateAsync(T entity);

        Task<(T entity, bool wasUpdated)> UpdateAsync(T entity);

        /// <summary>
        /// Deletes an entity. If entity implements ISoftDeletable, performs soft delete.
        /// Otherwise, performs hard delete.
        /// </summary>
        Task<T?> DeleteAsync(int id);

        /// <summary>
        /// Restores a soft-deleted entity (if it implements ISoftDeletable).
        /// Returns null if entity doesn't exist or isn't soft-deleted.
        /// </summary>
        Task<T?> RestoreAsync(int id);

        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
    }
}