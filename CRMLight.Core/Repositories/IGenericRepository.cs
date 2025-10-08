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

        Task<T?> DeleteAsync(int id);

        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
    }
}