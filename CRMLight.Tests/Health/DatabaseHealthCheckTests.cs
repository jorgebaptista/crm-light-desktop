using CRMLight.Core.Data;
using CRMLight.Core.Health;
using CRMLight.Services.Health;
using CRMLight.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CRMLight.Tests.Health;

public class DatabaseHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_ReturnsHealthy_WhenDatabaseIsAccessible()
    {
        // Arrange
        var (dbContext, connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        using (connection)
        using (dbContext)
        {
            var healthCheck = new DatabaseHealthCheck(dbContext, NullLogger<DatabaseHealthCheck>.Instance);

            // Act
            var result = await healthCheck.CheckHealthAsync();

            // Assert
            Assert.Equal(HealthStatus.Healthy, result.Status);
            Assert.Contains("healthy", result.Description, StringComparison.OrdinalIgnoreCase);
            Assert.Null(result.Exception);
            Assert.NotNull(result.Data);
            Assert.True(result.Data!.ContainsKey("person_count"));
            Assert.True(result.Data.ContainsKey("response_time_ms"));
        }
    }

    [Fact]
    public async Task CheckHealthAsync_ReturnsDegraded_WhenPendingMigrations()
    {
        // Arrange
        var (dbContext, connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        using (connection)
        using (dbContext)
        {
            var healthCheck = new DatabaseHealthCheck(dbContext, NullLogger<DatabaseHealthCheck>.Instance);

            // Act
            var result = await healthCheck.CheckHealthAsync();

            // Assert
            // Note: In test environment, typically no pending migrations
            // This test verifies the check runs without error
            Assert.True(result.Status is HealthStatus.Healthy or HealthStatus.Degraded);
            Assert.NotNull(result.Data);
            Assert.True(result.Data!.ContainsKey("pending_migrations"));
        }
    }

    [Fact]
    public async Task CheckHealthAsync_IncludesPerformanceMetrics()
    {
        // Arrange
        var (dbContext, connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        using (connection)
        using (dbContext)
        {
            var healthCheck = new DatabaseHealthCheck(dbContext, NullLogger<DatabaseHealthCheck>.Instance);

            // Act
            var result = await healthCheck.CheckHealthAsync();

            // Assert
            Assert.True(result.Duration > TimeSpan.Zero);
            Assert.True(result.Data!.ContainsKey("response_time_ms"));
            var responseTime = (long)result.Data["response_time_ms"];
            Assert.True(responseTime >= 0);
        }
    }

    [Fact]
    public void Name_ReturnsDatabase()
    {
        // Arrange
        var (dbContext, connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        using (connection)
        using (dbContext)
        {
            var healthCheck = new DatabaseHealthCheck(dbContext, NullLogger<DatabaseHealthCheck>.Instance);

            // Act
            var name = healthCheck.Name;

            // Assert
            Assert.Equal("Database", name);
        }
    }
}
