using CRMLight.Core.Health;
using CRMLight.Core.Services;
using CRMLight.Services.GoogleDrive;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace CRMLight.Services.Health;

/// <summary>
/// Health check for Google Drive connectivity and backup status
/// </summary>
public class GoogleDriveHealthCheck : IHealthCheck
{
    private readonly ICloudBackupService _backupService;
    private readonly ILogger<GoogleDriveHealthCheck> _logger;

    public string Name => "GoogleDrive";

    public GoogleDriveHealthCheck(ICloudBackupService backupService, ILogger<GoogleDriveHealthCheck> logger)
    {
        _backupService = backupService;
        _logger = logger;
    }

    public Task<HealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var data = new Dictionary<string, object>();

        try
        {
            // Check connection status
            var isConnected = _backupService.IsConnected;
            data["is_connected"] = isConnected;

            if (!isConnected)
            {
                stopwatch.Stop();
                return Task.FromResult(HealthCheckResult.Degraded(
                    "Google Drive is not connected (backup features unavailable)",
                    data: data,
                    duration: stopwatch.Elapsed));
            }

            // Get current status
            var status = _backupService.CurrentStatus;
            data["connection_state"] = status.ConnectionState.ToString();
            data["sync_state"] = status.SyncState.ToString();

            // Check for errors
            if (status.LastError != null)
            {
                data["last_error"] = status.LastError;
                data["consecutive_failures"] = status.ConsecutiveFailures;

                stopwatch.Stop();

                if (status.ConsecutiveFailures >= 3)
                {
                    return Task.FromResult(HealthCheckResult.Degraded(
                        $"Google Drive backup has {status.ConsecutiveFailures} consecutive failures",
                        data: data,
                        duration: stopwatch.Elapsed));
                }
            }

            // Check last successful backup time
            if (status.LastSuccessfulSyncUtc.HasValue)
            {
                var timeSinceLastBackup = DateTime.UtcNow - status.LastSuccessfulSyncUtc.Value;
                data["last_backup_ago_minutes"] = (int)timeSinceLastBackup.TotalMinutes;

                // Warn if no backup in last 24 hours
                if (timeSinceLastBackup > TimeSpan.FromHours(24))
                {
                    stopwatch.Stop();
                    return Task.FromResult(HealthCheckResult.Degraded(
                        $"Last successful backup was {timeSinceLastBackup.TotalHours:F1} hours ago",
                        data: data,
                        duration: stopwatch.Elapsed));
                }
            }

            stopwatch.Stop();
            data["response_time_ms"] = stopwatch.ElapsedMilliseconds;

            return Task.FromResult(HealthCheckResult.Healthy(
                "Google Drive backup is connected and functioning",
                data: data,
                duration: stopwatch.Elapsed));
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Google Drive health check failed");
            return Task.FromResult(HealthCheckResult.Unhealthy(
                "Google Drive health check failed",
                ex,
                data: data,
                duration: stopwatch.Elapsed));
        }
    }
}
