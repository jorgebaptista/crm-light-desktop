using CRMLight.Core.Data;
using CRMLight.Core.Health;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace CRMLight.Services.Health;

/// <summary>
/// Health check for database connectivity and basic functionality
/// </summary>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<DatabaseHealthCheck> _logger;

    public string Name => "Database";

    public DatabaseHealthCheck(AppDbContext dbContext, ILogger<DatabaseHealthCheck> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var data = new Dictionary<string, object>();

        try
        {
            // Test 1: Can connect to database
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
            {
                stopwatch.Stop();
                return HealthCheckResult.Unhealthy(
                    "Cannot connect to database",
                    duration: stopwatch.Elapsed);
            }

            // Test 2: Simple query to verify read access
            var personCount = await _dbContext.Persons.CountAsync(cancellationToken);
            data["person_count"] = personCount;

            // Test 3: Check pending migrations (should be zero)
            var pendingMigrations = await _dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
            var pendingCount = pendingMigrations.Count();
            data["pending_migrations"] = pendingCount;

            stopwatch.Stop();
            data["response_time_ms"] = stopwatch.ElapsedMilliseconds;

            if (pendingCount > 0)
            {
                return HealthCheckResult.Degraded(
                    $"Database has {pendingCount} pending migrations",
                    data: data,
                    duration: stopwatch.Elapsed);
            }

            return HealthCheckResult.Healthy(
                $"Database is healthy (query time: {stopwatch.ElapsedMilliseconds}ms)",
                data: data,
                duration: stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Database health check failed");
            return HealthCheckResult.Unhealthy(
                "Database health check failed",
                ex,
                data: data,
                duration: stopwatch.Elapsed);
        }
    }
}
