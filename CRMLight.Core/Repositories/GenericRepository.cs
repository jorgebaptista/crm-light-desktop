using CRMLight.Core.Data;
using CRMLight.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace CRMLight.Core.Repositories
{
    public class GenericRepository<T>(AppDbContext context) : IGenericRepository<T> where T : class
    {
        protected readonly AppDbContext _context = context;
        protected readonly DbSet<T> _dbSet = context.Set<T>();

        public async Task<List<T>> GetAllAsync()
        {
            return await _dbSet.AsNoTracking().ToListAsync();
        }

        public async Task<T?> GetByIdAsync(int id)
        {
            return await _dbSet.FindAsync(id);
        }

        public async Task<T?> GetByIdUntrackedAsync(int id)
        {
            var idProperty = typeof(T).GetProperty("ID");
            return idProperty == null
                ? null
                : await _dbSet.AsNoTracking()
                .FirstOrDefaultAsync(e => EF.Property<int>(e, "ID") == id);
        }

        public async Task<T> CreateAsync(T entity)
        {
            _dbSet.Add(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<(T entity, bool wasUpdated)> UpdateAsync(T entity)
        {
            // Clear any existing tracked entities to avoid conflicts
            _context.ChangeTracker.Clear();

            // Check if entity actually needs updating by comparing with DB version
            var existingEntity = await _dbSet.FindAsync(GetEntityId(entity));
            if (existingEntity != null && !HasChanges(existingEntity, entity))
            {
                // No changes detected, return existing entity without DB call
                return (existingEntity, false);
            }

            // Clear tracker again after the Find operation
            _context.ChangeTracker.Clear();

            // Now safely update
            _dbSet.Update(entity);
            await _context.SaveChangesAsync();
            return (entity, true);
        }

        /// <summary>
        /// Deletes an entity. If entity implements ISoftDeletable, performs soft delete.
        /// Otherwise, performs hard delete.
        /// </summary>
        public async Task<T?> DeleteAsync(int id)
        {
            var entity = await GetByIdAsync(id);
            if (entity != null)
            {
                if (entity is ISoftDeletable softDeletable)
                {
                    // Soft delete: set deletion timestamp
                    softDeletable.DeletedAt = DateTime.UtcNow;
                    softDeletable.DeletedBy = "System"; // TODO: Get from auth context when available
                    _dbSet.Update(entity);
                }
                else
                {
                    // Hard delete for non-soft-deletable entities
                    _dbSet.Remove(entity);
                }
                await _context.SaveChangesAsync();
            }
            return entity;
        }

        /// <summary>
        /// Restores a soft-deleted entity (if it implements ISoftDeletable).
        /// </summary>
        public async Task<T?> RestoreAsync(int id)
        {
            // Need to query with IgnoreQueryFilters to find soft-deleted records
            var entity = await _dbSet
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(e => EF.Property<int>(e, "ID") == id);

            if (entity is ISoftDeletable softDeletable && softDeletable.DeletedAt != null)
            {
                // Restore: clear deletion fields
                softDeletable.DeletedAt = null;
                softDeletable.DeletedBy = null;
                _dbSet.Update(entity);
                await _context.SaveChangesAsync();
                return entity;
            }

            return null;
        }

        public async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.AnyAsync(predicate);
        }

        private static object? GetEntityId(T entity)
        {
            var idProperty = typeof(T).GetProperty("ID");
            return idProperty?.GetValue(entity);
        }

        private static bool HasChanges(T existing, T updated)
        {
            // Simple property comparison - can be enhanced for specific types
            var properties = typeof(T).GetProperties()
                .Where(p => p.CanRead && p.Name != "ID" &&
                            (!typeof(System.Collections.IEnumerable).IsAssignableFrom(p.PropertyType) ||
                             p.PropertyType == typeof(string))) // Exclude collections except string
                .ToList();

            foreach (var property in properties)
            {
                var existingValue = property.GetValue(existing);
                var updatedValue = property.GetValue(updated);

                if (!Equals(existingValue, updatedValue))
                {
                    return true;
                }
            }

            return false;
        }
    }
}