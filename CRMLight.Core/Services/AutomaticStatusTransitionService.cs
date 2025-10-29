using CRMLight.Core.Models;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

/// <summary>
/// Background service that automatically manages member status transitions.
/// Runs daily to demote overdue Socios to Inactive and archive long-term Inactive members to Cliente.
/// </summary>
public class AutomaticStatusTransitionService(PersonService personService, ILogger<AutomaticStatusTransitionService>? logger = null)
{
    private readonly PersonService _personService = personService ?? throw new ArgumentNullException(nameof(personService));
    private readonly ILogger? _logger = logger;

    /// <summary>
    /// Runs the daily maintenance routine for automatic status transitions.
    /// - Demotes Socios with quotas overdue > 30 days to Inactive status
    /// - Archives Inactive members > 90 days to Cliente status
    /// </summary>
    /// <returns>Total number of status transitions performed</returns>
    public async Task<int> RunDailyMaintenanceAsync()
    {
        try
        {
            _logger?.LogInformation("Starting automatic status transition maintenance");

            // Grace period: 30 days after quota due date before demotion
            const int gracePeriodDays = 30;

            // Archive threshold: 90 days of inactivity before archiving to Cliente
            const int archiveThresholdDays = 90;

            // Step 1: Demote overdue Socios to Inactive
            _logger?.LogInformation("Checking for overdue Socios (grace period: {GraceDays} days)", gracePeriodDays);
            var demotedMembers = await _personService.AutoDemoteOverdueMembersAsync(gracePeriodDays);
            var demotedToInactive = demotedMembers.Count;

            if (demotedToInactive > 0)
            {
                _logger?.LogInformation("Demoted {Count} overdue Socios to Inactive status", demotedToInactive);
            }
            else
            {
                _logger?.LogInformation("No overdue Socios found requiring demotion");
            }

            // Step 2: Archive long-term Inactive members to Cliente
            _logger?.LogInformation("Checking for long-term Inactive members (threshold: {ThresholdDays} days)", archiveThresholdDays);
            var archivedToCliente = await _personService.ArchiveLongTermInactiveMembersAsync(archiveThresholdDays);

            if (archivedToCliente > 0)
            {
                _logger?.LogInformation("Archived {Count} long-term Inactive members to Cliente status", archivedToCliente);
            }
            else
            {
                _logger?.LogInformation("No long-term Inactive members found requiring archival");
            }

            var totalTransitions = demotedToInactive + archivedToCliente;
            _logger?.LogInformation("Automatic status transition maintenance completed. Total transitions: {Total}", totalTransitions);

            return totalTransitions;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during automatic status transition maintenance");
            throw;
        }
    }
}
