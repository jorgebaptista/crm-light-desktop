namespace CRMLight.Core.Health;

/// <summary>
/// Represents the health status of a component
/// </summary>
public enum HealthStatus
{
    /// <summary>
    /// Component is healthy and functioning normally
    /// </summary>
    Healthy,

    /// <summary>
    /// Component is degraded but still functional
    /// </summary>
    Degraded,

    /// <summary>
    /// Component is unhealthy and not functioning
    /// </summary>
    Unhealthy
}

/// <summary>
/// Represents the result of a health check
/// </summary>
public sealed class HealthCheckResult
{
    /// <summary>
    /// Gets the health status
    /// </summary>
    public HealthStatus Status { get; }

    /// <summary>
    /// Gets the description of the health check result
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Gets the exception that caused the health check to fail, if any
    /// </summary>
    public Exception? Exception { get; }

    /// <summary>
    /// Gets additional data about the health check
    /// </summary>
    public IReadOnlyDictionary<string, object>? Data { get; }

    /// <summary>
    /// Gets the duration of the health check
    /// </summary>
    public TimeSpan Duration { get; }

    private HealthCheckResult(
        HealthStatus status,
        string description,
        Exception? exception = null,
        Dictionary<string, object>? data = null,
        TimeSpan duration = default)
    {
        Status = status;
        Description = description;
        Exception = exception;
        Data = data;
        Duration = duration;
    }

    /// <summary>
    /// Creates a healthy result
    /// </summary>
    public static HealthCheckResult Healthy(string description, Dictionary<string, object>? data = null, TimeSpan duration = default) =>
        new(HealthStatus.Healthy, description, data: data, duration: duration);

    /// <summary>
    /// Creates a degraded result
    /// </summary>
    public static HealthCheckResult Degraded(string description, Exception? exception = null, Dictionary<string, object>? data = null, TimeSpan duration = default) =>
        new(HealthStatus.Degraded, description, exception, data, duration);

    /// <summary>
    /// Creates an unhealthy result
    /// </summary>
    public static HealthCheckResult Unhealthy(string description, Exception? exception = null, Dictionary<string, object>? data = null, TimeSpan duration = default) =>
        new(HealthStatus.Unhealthy, description, exception, data, duration);
}

/// <summary>
/// Interface for health check implementations
/// </summary>
public interface IHealthCheck
{
    /// <summary>
    /// Gets the name of the health check
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Performs the health check asynchronously
    /// </summary>
    Task<HealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Service to aggregate and execute health checks
/// </summary>
public class HealthCheckService
{
    private readonly IEnumerable<IHealthCheck> _healthChecks;

    public HealthCheckService(IEnumerable<IHealthCheck> healthChecks)
    {
        _healthChecks = healthChecks;
    }

    /// <summary>
    /// Executes all registered health checks and returns the results
    /// </summary>
    public async Task<HealthCheckReport> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, HealthCheckResult>();
        var overallStatus = HealthStatus.Healthy;

        foreach (var healthCheck in _healthChecks)
        {
            try
            {
                var result = await healthCheck.CheckHealthAsync(cancellationToken);
                results[healthCheck.Name] = result;

                // Aggregate status (worst wins)
                if (result.Status > overallStatus)
                {
                    overallStatus = result.Status;
                }
            }
            catch (Exception ex)
            {
                var result = HealthCheckResult.Unhealthy(
                    $"Health check '{healthCheck.Name}' threw an exception",
                    ex);
                results[healthCheck.Name] = result;
                overallStatus = HealthStatus.Unhealthy;
            }
        }

        return new HealthCheckReport(overallStatus, results);
    }
}

/// <summary>
/// Report containing all health check results
/// </summary>
public sealed class HealthCheckReport
{
    /// <summary>
    /// Gets the overall health status
    /// </summary>
    public HealthStatus Status { get; }

    /// <summary>
    /// Gets the individual health check results
    /// </summary>
    public IReadOnlyDictionary<string, HealthCheckResult> Results { get; }

    /// <summary>
    /// Gets the total duration of all health checks
    /// </summary>
    public TimeSpan TotalDuration => TimeSpan.FromMilliseconds(
        Results.Values.Sum(r => r.Duration.TotalMilliseconds));

    public HealthCheckReport(HealthStatus status, Dictionary<string, HealthCheckResult> results)
    {
        Status = status;
        Results = results;
    }

    /// <summary>
    /// Gets whether all health checks passed
    /// </summary>
    public bool IsHealthy => Status == HealthStatus.Healthy;
}
