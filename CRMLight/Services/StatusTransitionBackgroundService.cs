using CRMLight.Core.Services;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services;

/// <summary>
/// Background service that runs automatic status transition maintenance.
/// Executes on app startup and then once daily at midnight.
/// </summary>
public partial class StatusTransitionBackgroundService(
    AutomaticStatusTransitionService transitionService,
    ILogger<StatusTransitionBackgroundService>? logger = null) : IDisposable
{
    private readonly AutomaticStatusTransitionService _transitionService = transitionService ?? throw new ArgumentNullException(nameof(transitionService));
    private readonly ILogger? _logger = logger;
    private PeriodicTimer? _timer;
    private Task? _timerTask;
    private CancellationTokenSource? _cts;

    /// <summary>
    /// Starts the background service.
    /// Runs maintenance immediately on startup, then schedules daily execution at midnight.
    /// </summary>
    public void Start()
    {
        if (_timerTask is not null)
        {
            _logger?.LogWarning("StatusTransitionBackgroundService already started");
            return;
        }

        _logger?.LogInformation("Starting StatusTransitionBackgroundService");
        _cts = new CancellationTokenSource();

        // Run immediately on startup
        _ = Task.Run(async () =>
        {
            try
            {
                _logger?.LogInformation("Running initial status transition maintenance on app startup");
                await _transitionService.RunDailyMaintenanceAsync();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error during initial status transition maintenance");
            }
        });

        // Calculate time until next midnight
        var now = DateTime.Now;
        var midnight = DateTime.Today.AddDays(1); // Tomorrow at 00:00
        var delayUntilMidnight = midnight - now;

        _logger?.LogInformation("Scheduling daily maintenance at midnight (next run in {Hours:F1} hours)", delayUntilMidnight.TotalHours);

        // Start background task that waits until midnight, then runs daily
        _timerTask = RunDailyMaintenanceLoopAsync(delayUntilMidnight, _cts.Token);
    }

    private async Task RunDailyMaintenanceLoopAsync(TimeSpan initialDelay, CancellationToken cancellationToken)
    {
        try
        {
            // Wait until first midnight
            await Task.Delay(initialDelay, cancellationToken);

            // Create a daily timer (24 hours)
            _timer = new PeriodicTimer(TimeSpan.FromHours(24));

            // Run at midnight each day
            while (await _timer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    _logger?.LogInformation("Running scheduled daily status transition maintenance");
                    await _transitionService.RunDailyMaintenanceAsync();
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error during scheduled status transition maintenance");
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger?.LogInformation("StatusTransitionBackgroundService cancelled");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Unexpected error in StatusTransitionBackgroundService");
        }
    }

    public void Dispose()
    {
        _logger?.LogInformation("Stopping StatusTransitionBackgroundService");
        _cts?.Cancel();
        _timer?.Dispose();
        _cts?.Dispose();
        GC.SuppressFinalize(this);
    }
}
