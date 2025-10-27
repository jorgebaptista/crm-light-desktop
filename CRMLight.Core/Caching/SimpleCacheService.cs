using System.Collections.Concurrent;

namespace CRMLight.Core.Caching;

/// <summary>
/// Simple in-memory cache service for desktop applications.
/// Thread-safe implementation using ConcurrentDictionary.
/// </summary>
public class SimpleCacheService : IDisposable
{
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();
    private readonly Timer _cleanupTimer;
    private bool _disposed;

    public SimpleCacheService()
    {
        // Cleanup expired entries every 5 minutes
        _cleanupTimer = new Timer(CleanupExpiredEntries, null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
    }

    /// <summary>
    /// Gets a value from cache or creates it using the provided factory
    /// </summary>
    /// <typeparam name="T">Type of the cached value</typeparam>
    /// <param name="key">Unique cache key</param>
    /// <param name="factory">Factory function to create the value if not cached</param>
    /// <param name="expiresIn">Sliding expiration duration. Null means no expiration.</param>
    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan? expiresIn = null)
    {
        // Try to get existing valid entry
        if (_cache.TryGetValue(key, out var entry))
        {
            if (!entry.IsExpired)
            {
                entry.UpdateLastAccess();
                return (T)entry.Value;
            }

            // Remove expired entry
            _cache.TryRemove(key, out _);
        }

        // Create new value
        var value = await factory();
        var newEntry = new CacheEntry(value!, expiresIn);
        _cache[key] = newEntry;

        return value;
    }

    /// <summary>
    /// Gets a value from cache synchronously or creates it using the provided factory
    /// </summary>
    public T GetOrCreate<T>(
        string key,
        Func<T> factory,
        TimeSpan? expiresIn = null)
    {
        // Try to get existing valid entry
        if (_cache.TryGetValue(key, out var entry))
        {
            if (!entry.IsExpired)
            {
                entry.UpdateLastAccess();
                return (T)entry.Value;
            }

            // Remove expired entry
            _cache.TryRemove(key, out _);
        }

        // Create new value
        var value = factory();
        var newEntry = new CacheEntry(value!, expiresIn);
        _cache[key] = newEntry;

        return value;
    }

    /// <summary>
    /// Removes a specific key from the cache
    /// </summary>
    public void Invalidate(string key)
    {
        _cache.TryRemove(key, out _);
    }

    /// <summary>
    /// Removes all keys matching the pattern (simple contains match)
    /// </summary>
    public void InvalidatePattern(string pattern)
    {
        var keysToRemove = _cache.Keys
            .Where(k => k.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var key in keysToRemove)
        {
            _cache.TryRemove(key, out _);
        }
    }

    /// <summary>
    /// Clears all cached entries
    /// </summary>
    public void Clear()
    {
        _cache.Clear();
    }

    /// <summary>
    /// Gets the number of cached entries
    /// </summary>
    public int Count => _cache.Count;

    private void CleanupExpiredEntries(object? state)
    {
        var expiredKeys = _cache
            .Where(kvp => kvp.Value.IsExpired)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in expiredKeys)
        {
            _cache.TryRemove(key, out _);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        _cleanupTimer?.Dispose();
        _cache.Clear();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private class CacheEntry
    {
        public object Value { get; }
        public TimeSpan? SlidingExpiration { get; }
        public DateTime LastAccessed { get; private set; }

        public CacheEntry(object value, TimeSpan? slidingExpiration)
        {
            Value = value;
            SlidingExpiration = slidingExpiration;
            LastAccessed = DateTime.UtcNow;
        }

        public bool IsExpired =>
            SlidingExpiration.HasValue &&
            (DateTime.UtcNow - LastAccessed) > SlidingExpiration.Value;

        public void UpdateLastAccess()
        {
            LastAccessed = DateTime.UtcNow;
        }
    }
}
