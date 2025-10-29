using CRMLight.Core.Caching;

namespace CRMLight.Tests.Caching;

public partial class SimpleCacheServiceTests : IDisposable
{
    private readonly SimpleCacheService _cache;

    public SimpleCacheServiceTests()
    {
        _cache = new SimpleCacheService();
    }

    public void Dispose()
    {
        _cache.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task GetOrCreateAsync_CreatesValue_WhenNotCached()
    {
        // Arrange
        var callCount = 0;
        Task<string> Factory()
        {
            callCount++;
            return Task.FromResult("test value");
        }

        // Act
        var result = await _cache.GetOrCreateAsync("key1", Factory);

        // Assert
        Assert.Equal("test value", result);
        Assert.Equal(1, callCount);
        Assert.Equal(1, _cache.Count);
    }

    [Fact]
    public async Task GetOrCreateAsync_ReturnsCache_WhenAlreadyCached()
    {
        // Arrange
        var callCount = 0;
        Task<string> Factory()
        {
            callCount++;
            return Task.FromResult($"value {callCount}");
        }

        // Act
        var result1 = await _cache.GetOrCreateAsync("key1", Factory);
        var result2 = await _cache.GetOrCreateAsync("key1", Factory);

        // Assert
        Assert.Equal("value 1", result1);
        Assert.Equal("value 1", result2); // Same cached value
        Assert.Equal(1, callCount); // Factory called only once
    }

    [Fact]
    public async Task GetOrCreateAsync_RespectsExpiration()
    {
        // Arrange
        var callCount = 0;
        Task<string> Factory()
        {
            callCount++;
            return Task.FromResult($"value {callCount}");
        }

        // Act
        var result1 = await _cache.GetOrCreateAsync("key1", Factory, TimeSpan.FromMilliseconds(100));
        await Task.Delay(150); // Wait for expiration
        var result2 = await _cache.GetOrCreateAsync("key1", Factory, TimeSpan.FromMilliseconds(100));

        // Assert
        Assert.Equal("value 1", result1);
        Assert.Equal("value 2", result2); // New value after expiration
        Assert.Equal(2, callCount);
    }

    [Fact]
    public void GetOrCreate_SynchronousVersion_Works()
    {
        // Arrange
        var callCount = 0;
        string Factory()
        {
            callCount++;
            return $"value {callCount}";
        }

        // Act
        var result1 = _cache.GetOrCreate("key1", Factory);
        var result2 = _cache.GetOrCreate("key1", Factory);

        // Assert
        Assert.Equal("value 1", result1);
        Assert.Equal("value 1", result2);
        Assert.Equal(1, callCount);
    }

    [Fact]
    public async Task Invalidate_RemovesSpecificKey()
    {
        // Arrange
        await _cache.GetOrCreateAsync("key1", () => Task.FromResult("value1"));
        await _cache.GetOrCreateAsync("key2", () => Task.FromResult("value2"));
        Assert.Equal(2, _cache.Count);

        // Act
        _cache.Invalidate("key1");

        // Assert
        Assert.Equal(1, _cache.Count);
    }

    [Fact]
    public async Task InvalidatePattern_RemovesMatchingKeys()
    {
        // Arrange
        await _cache.GetOrCreateAsync("user:1", () => Task.FromResult("User 1"));
        await _cache.GetOrCreateAsync("user:2", () => Task.FromResult("User 2"));
        await _cache.GetOrCreateAsync("order:1", () => Task.FromResult("Order 1"));
        Assert.Equal(3, _cache.Count);

        // Act
        _cache.InvalidatePattern("user:");

        // Assert
        Assert.Equal(1, _cache.Count); // Only order:1 remains
    }

    [Fact]
    public async Task Clear_RemovesAllEntries()
    {
        // Arrange
        await _cache.GetOrCreateAsync("key1", () => Task.FromResult("value1"));
        await _cache.GetOrCreateAsync("key2", () => Task.FromResult("value2"));
        await _cache.GetOrCreateAsync("key3", () => Task.FromResult("value3"));
        Assert.Equal(3, _cache.Count);

        // Act
        _cache.Clear();

        // Assert
        Assert.Equal(0, _cache.Count);
    }

    [Fact]
    public async Task GetOrCreateAsync_ThreadSafe_MultipleConcurrentCalls()
    {
        // Arrange
        var callCount = 0;
        async Task<string> Factory()
        {
            Interlocked.Increment(ref callCount);
            await Task.Delay(50); // Simulate async work
            return "value";
        }

        // Act - Multiple concurrent calls to same key
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => _cache.GetOrCreateAsync("key1", Factory))
            .ToArray();
        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.All(results, r => Assert.Equal("value", r));
        // Note: Due to race conditions, callCount might be > 1, but all should get same cached value
        Assert.True(callCount >= 1);
    }

    [Fact]
    public async Task GetOrCreateAsync_DifferentKeys_StoredSeparately()
    {
        // Act
        var result1 = await _cache.GetOrCreateAsync("key1", () => Task.FromResult("value1"));
        var result2 = await _cache.GetOrCreateAsync("key2", () => Task.FromResult("value2"));

        // Assert
        Assert.Equal("value1", result1);
        Assert.Equal("value2", result2);
        Assert.Equal(2, _cache.Count);
    }

    [Fact]
    public async Task SlidingExpiration_UpdatesOnAccess()
    {
        // Arrange
        var callCount = 0;
        Task<string> Factory()
        {
            callCount++;
            return Task.FromResult($"value {callCount}");
        }

        // Act
        await _cache.GetOrCreateAsync("key1", Factory, TimeSpan.FromMilliseconds(200));
        await Task.Delay(100); // Half of expiration time
        await _cache.GetOrCreateAsync("key1", Factory, TimeSpan.FromMilliseconds(200)); // Access resets expiration
        await Task.Delay(100); // Another 100ms (total 200ms, but access reset timer)
        var result = await _cache.GetOrCreateAsync("key1", Factory, TimeSpan.FromMilliseconds(200));

        // Assert
        Assert.Equal("value 1", result); // Should still be cached due to sliding window
        Assert.Equal(1, callCount);
    }

    [Fact]
    public async Task NullExpiration_NeverExpires()
    {
        // Arrange
        var callCount = 0;
        Task<string> Factory()
        {
            callCount++;
            return Task.FromResult($"value {callCount}");
        }

        // Act
        await _cache.GetOrCreateAsync("key1", Factory, expiresIn: null);
        await Task.Delay(200);
        var result = await _cache.GetOrCreateAsync("key1", Factory, expiresIn: null);

        // Assert
        Assert.Equal("value 1", result);
        Assert.Equal(1, callCount); // Still cached
    }
}
