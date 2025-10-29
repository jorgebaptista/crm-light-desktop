using System.Text.Json;
using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

/// <summary>
/// Service for managing Person entities in the unified CRM system.
/// Provides CRUD operations, status management (promotion/demotion), and filtering.
/// Replaces SocioService and ClienteService with unified status-based approach.
/// </summary>
public class PersonService : CrudService<Person>
{
    private readonly AppDbContext _context;
    private readonly ILogger<PersonService> _logger;

    public PersonService(
        IGenericRepository<Person> repository,
        AppDbContext context,
        ILogger<PersonService> logger) : base(repository)
    {
        _context = context;
        _logger = logger;
    }

    // ==================== CRUD Operations ====================

    /// <summary>
    /// Retrieves all persons from the database (all statuses).
    /// </summary>
    public Task<List<Person>> GetAllPersonsAsync() => GetAllAsync();

    /// <summary>
    /// Retrieves a specific person by their unique identifier.
    /// </summary>
    public Task<Person?> GetPersonByIdAsync(int id) => GetByIdAsync(id);

    /// <summary>
    /// Retrieves a specific person by their unique identifier without tracking changes.
    /// Use this for read-only operations to improve performance.
    /// </summary>
    public Task<Person?> GetPersonByIdUntrackedAsync(int id) => Repo.GetByIdUntrackedAsync(id);

    /// <summary>
    /// Adds a new person to the database.
    /// </summary>
    public Task<Person> AddPersonAsync(Person person) => AddAsync(person);

    /// <summary>
    /// Updates an existing person in the database.
    /// </summary>
    public Task<(Person person, bool wasUpdated)> UpdatePersonAsync(Person person) => UpdateAsync(person);

    /// <summary>
    /// Soft-deletes a person by marking them as deleted (sets DeletedAt timestamp).
    /// </summary>
    public Task<Person?> DeletePersonAsync(int id) => DeleteAsync(id);

    // ==================== Status-Based Filtering ====================

    /// <summary>
    /// Gets all active Socios (Status = Socio, not soft-deleted).
    /// </summary>
    public async Task<List<Person>> GetActiveMembersAsync()
    {
        _logger.LogInformation("Retrieving all active members (Status = Socio)");
        return await _context.Persons
            .Where(p => p.Status == PersonStatus.Socio)
            .OrderBy(p => p.NomeCompleto)
            .ToListAsync();
    }

    /// <summary>
    /// Gets all members (Socios + Inactive) - used for Socios page to show both active and suspended members.
    /// </summary>
    public async Task<List<Person>> GetAllMembersAsync()
    {
        _logger.LogInformation("Retrieving all members (Status = Socio or Inactive)");
        return await _context.Persons
            .Where(p => p.Status == PersonStatus.Socio || p.Status == PersonStatus.Inactive)
            .OrderBy(p => p.NomeCompleto)
            .ToListAsync();
    }

    /// <summary>
    /// Gets all Clientes (Status = Cliente, not soft-deleted).
    /// </summary>
    public async Task<List<Person>> GetClientesAsync()
    {
        _logger.LogInformation("Retrieving all clientes (Status = Cliente)");
        return await _context.Persons
            .Where(p => p.Status == PersonStatus.Cliente)
            .OrderBy(p => p.NomeCompleto)
            .ToListAsync();
    }

    /// <summary>
    /// Gets all inactive persons (Status = Inactive, not soft-deleted).
    /// </summary>
    public async Task<List<Person>> GetInactiveMembersAsync()
    {
        _logger.LogInformation("Retrieving all inactive members (Status = Inactive)");
        return await _context.Persons
            .Where(p => p.Status == PersonStatus.Inactive)
            .OrderBy(p => p.NomeCompleto)
            .ToListAsync();
    }

    /// <summary>
    /// Gets recently inactive members (within last N days).
    /// Useful for displaying "recently expired" members who may want to renew.
    /// </summary>
    public async Task<List<Person>> GetRecentlyInactiveMembersAsync(int daysThreshold = 90)
    {
        var cutoff = DateTime.UtcNow.AddDays(-daysThreshold);
        _logger.LogInformation("Retrieving members inactive within last {Days} days", daysThreshold);

        return await _context.Persons
            .Where(p => p.Status == PersonStatus.Inactive &&
                        p.DataSuspensao.HasValue &&
                        p.DataSuspensao.Value >= cutoff)
            .OrderByDescending(p => p.DataSuspensao)
            .ToListAsync();
    }

    /// <summary>
    /// Gets members with overdue quotas (Status = Socio but quota expired).
    /// These members are candidates for automatic demotion to Inactive.
    /// </summary>
    public async Task<List<Person>> GetOverdueMembersAsync()
    {
        var today = DateTime.Today;
        _logger.LogInformation("Retrieving members with overdue quotas");

        return await _context.Persons
            .Where(p => p.Status == PersonStatus.Socio &&
                        p.DataVencimentoQuotas.HasValue &&
                        p.DataVencimentoQuotas.Value < today)
            .OrderBy(p => p.DataVencimentoQuotas)
            .ToListAsync();
    }

    // ==================== Status Management (Promotion/Demotion) ====================

    /// <summary>
    /// Promotes a Cliente to active Socio status.
    /// Sets membership fields (DataAdesao, TipoQuota, DataVencimentoQuotas) and clears suspension date.
    /// </summary>
    /// <param name="personId">ID of the person to promote</param>
    /// <param name="dataAdesao">Membership start date (use existing if person was previously a Socio)</param>
    /// <param name="tipoQuota">Quota type (Semestral/Anual/Bianual)</param>
    /// <param name="valorQuotasCustom">Optional custom quota amount in cents (null = use default)</param>
    /// <returns>Updated Person entity</returns>
    public async Task<Person> PromoteToSocioAsync(
        int personId,
        DateTime dataAdesao,
        TipoQuota tipoQuota,
        int? valorQuotasCustom = null)
    {
        var person = await GetPersonByIdAsync(personId);
        if (person == null)
        {
            _logger.LogWarning("Cannot promote person {PersonId}: not found", personId);
            throw new InvalidOperationException($"Person with ID {personId} not found");
        }

        if (person.Status == PersonStatus.Socio)
        {
            _logger.LogWarning("Person {PersonId} ({Name}) is already a Socio", personId, person.NomeCompleto);
            throw new InvalidOperationException($"{person.NomeCompleto} is already an active Socio");
        }

        var oldStatus = person.Status;

        // Update status and membership fields
        person.Status = PersonStatus.Socio;
        person.DataAdesao ??= dataAdesao; // Keep original if already set (former member rejoining)
        person.TipoQuota = tipoQuota;
        person.DataVencimentoQuotas = DateUtils.CalculateQuotaDueDate(dataAdesao, tipoQuota);
        person.ValorQuotas = valorQuotasCustom;
        person.DataSuspensao = null; // Clear suspension
        person.ModifiedUtc = DateTime.UtcNow;

        // Log status change in history
        AddStatusChangeToHistory(person, oldStatus, PersonStatus.Socio, "Promoted to active member");

        await UpdatePersonAsync(person);

        _logger.LogInformation(
            "Promoted person {PersonId} ({Name}) from {OldStatus} to Socio. Quota: {QuotaType}, Due: {DueDate}",
            personId, person.NomeCompleto, oldStatus, tipoQuota, person.DataVencimentoQuotas);

        return person;
    }

    /// <summary>
    /// Demotes a Socio to Cliente status (stops paying quotas, but remains in system).
    /// Clears quota-related fields and sets suspension date.
    /// </summary>
    /// <param name="personId">ID of the person to demote</param>
    /// <param name="reason">Reason for demotion (e.g., "Requested cancellation", "Non-payment")</param>
    /// <returns>Updated Person entity</returns>
    public async Task<Person> DemoteToClienteAsync(int personId, string reason)
    {
        var person = await GetPersonByIdAsync(personId);
        if (person == null)
        {
            _logger.LogWarning("Cannot demote person {PersonId}: not found", personId);
            throw new InvalidOperationException($"Person with ID {personId} not found");
        }

        if (person.Status == PersonStatus.Cliente)
        {
            _logger.LogWarning("Person {PersonId} ({Name}) is already a Cliente", personId, person.NomeCompleto);
            throw new InvalidOperationException($"{person.NomeCompleto} is already a Cliente");
        }

        var oldStatus = person.Status;

        // Update status and clear membership fields
        person.Status = PersonStatus.Cliente;
        person.DataVencimentoQuotas = null;
        person.TipoQuota = null;
        person.ValorQuotas = null; // Clear custom quota amount
        person.DataSuspensao = DateTime.UtcNow;
        person.ModifiedUtc = DateTime.UtcNow;

        // NOTE: We preserve DataAdesao (original join date) for historical record

        // Log status change in history
        AddStatusChangeToHistory(person, oldStatus, PersonStatus.Cliente, reason);

        await UpdatePersonAsync(person);

        _logger.LogInformation(
            "Demoted person {PersonId} ({Name}) from {OldStatus} to Cliente. Reason: {Reason}",
            personId, person.NomeCompleto, oldStatus, reason);

        return person;
    }

    /// <summary>
    /// Marks a Socio as Inactive (quota expired, not renewed, but retains membership history).
    /// This is typically done automatically when quotas expire.
    /// Sets suspension date but retains quota-related fields for reference.
    /// </summary>
    /// <param name="personId">ID of the person to mark inactive</param>
    /// <param name="reason">Reason for inactivation (e.g., "Quota expired", "Failed to renew")</param>
    /// <returns>Updated Person entity</returns>
    public async Task<Person> DemoteToInactiveAsync(int personId, string reason)
    {
        var person = await GetPersonByIdAsync(personId);
        if (person == null)
        {
            _logger.LogWarning("Cannot mark person {PersonId} inactive: not found", personId);
            throw new InvalidOperationException($"Person with ID {personId} not found");
        }

        if (person.Status == PersonStatus.Inactive)
        {
            _logger.LogWarning("Person {PersonId} ({Name}) is already Inactive", personId, person.NomeCompleto);
            throw new InvalidOperationException($"{person.NomeCompleto} is already Inactive");
        }

        var oldStatus = person.Status;

        // Update status and set suspension date
        person.Status = PersonStatus.Inactive;
        person.DataSuspensao = DateTime.UtcNow;
        person.ModifiedUtc = DateTime.UtcNow;

        // NOTE: We preserve quota fields (TipoQuota, DataVencimentoQuotas, DataAdesao) for historical record

        // Log status change in history
        AddStatusChangeToHistory(person, oldStatus, PersonStatus.Inactive, reason);

        await UpdatePersonAsync(person);

        _logger.LogInformation(
            "Marked person {PersonId} ({Name}) as Inactive (from {OldStatus}). Reason: {Reason}",
            personId, person.NomeCompleto, oldStatus, reason);

        return person;
    }

    /// <summary>
    /// Automatically demotes overdue members to Inactive status.
    /// Should be called periodically (e.g., daily background job).
    /// </summary>
    /// <param name="gracePeriodDays">Number of days after due date before marking inactive</param>
    /// <returns>List of persons who were demoted</returns>
    public async Task<List<Person>> AutoDemoteOverdueMembersAsync(int gracePeriodDays = 30)
    {
        var cutoffDate = DateTime.Today.AddDays(-gracePeriodDays);
        var overdueMembers = await _context.Persons
            .Where(p => p.Status == PersonStatus.Socio &&
                        p.DataVencimentoQuotas.HasValue &&
                        p.DataVencimentoQuotas.Value < cutoffDate)
            .ToListAsync();

        _logger.LogInformation(
            "Auto-demoting {Count} members overdue by {Days}+ days",
            overdueMembers.Count, gracePeriodDays);

        var demoted = new List<Person>();
        foreach (var member in overdueMembers)
        {
            try
            {
                var reason = $"Quota expired on {member.DataVencimentoQuotas:yyyy-MM-dd} (auto-demoted after {gracePeriodDays} day grace period)";
                var demotedPerson = await DemoteToInactiveAsync(member.ID, reason);
                demoted.Add(demotedPerson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to auto-demote person {PersonId} ({Name})",
                    member.ID, member.NomeCompleto);
            }
        }

        _logger.LogInformation("Successfully auto-demoted {Count} members", demoted.Count);
        return demoted;
    }

    /// <summary>
    /// Archives long-term Inactive members to Cliente status.
    /// Inactive members who have not renewed within the threshold period are considered "lapsed"
    /// and are automatically converted to Cliente status, clearing their membership quota fields.
    /// </summary>
    /// <param name="daysThreshold">Number of days of inactivity before archiving (default: 90 days)</param>
    /// <returns>Number of members archived</returns>
    public async Task<int> ArchiveLongTermInactiveMembersAsync(int daysThreshold = 90)
    {
        var cutoffDate = DateTime.Today.AddDays(-daysThreshold);
        var longTermInactive = await _context.Persons
            .Where(p => p.Status == PersonStatus.Inactive &&
                        p.DataSuspensao.HasValue &&
                        p.DataSuspensao.Value < cutoffDate)
            .ToListAsync();

        _logger.LogInformation(
            "Auto-archiving {Count} members inactive for {Days}+ days",
            longTermInactive.Count, daysThreshold);

        var archived = 0;
        foreach (var member in longTermInactive)
        {
            try
            {
                var reason = $"Suspended on {member.DataSuspensao:yyyy-MM-dd} (auto-archived after {daysThreshold} days of inactivity)";
                await DemoteToClienteAsync(member.ID, reason);
                archived++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to auto-archive person {PersonId} ({Name})",
                    member.ID, member.NomeCompleto);
            }
        }

        _logger.LogInformation("Successfully auto-archived {Count} members to Cliente status", archived);
        return archived;
    }

    // ==================== Quota Management ====================

    /// <summary>
    /// Rolls back a person's membership due date by the specified quota type period.
    /// If the resulting date is in the past, sets the due date to null.
    /// </summary>
    /// <param name="person">The person to roll back</param>
    /// <param name="quotaType">The quota type period to roll back (defaults to person's current type)</param>
    /// <returns>The new due date after rollback, or null if it would be in the past</returns>
    public static DateTime? RollbackQuotaPeriod(Person person, TipoQuota? quotaType = null)
    {
        if (!person.DataVencimentoQuotas.HasValue || person.TipoQuota == null)
            return null;

        var typeToRollback = quotaType ?? person.TipoQuota.Value;
        var months = typeToRollback.GetMonths();
        var newDue = person.DataVencimentoQuotas.Value.AddMonths(-months);

        return newDue.Date < DateTime.Today ? null : newDue;
    }

    /// <summary>
    /// Rolls back a person's membership and updates the database.
    /// </summary>
    /// <param name="person">The person to roll back</param>
    /// <param name="quotaType">The quota type period to roll back (defaults to person's current type)</param>
    /// <returns>The updated person with the new due date</returns>
    public async Task<Person> RollbackQuotaPeriodAndSaveAsync(Person person, TipoQuota? quotaType = null)
    {
        person.DataVencimentoQuotas = RollbackQuotaPeriod(person, quotaType);
        person.ModifiedUtc = DateTime.UtcNow;
        await UpdatePersonAsync(person);

        _logger.LogInformation(
            "Rolled back quota period for person {PersonId} ({Name}). New due date: {DueDate}",
            person.ID, person.NomeCompleto, person.DataVencimentoQuotas);

        return person;
    }

    // ==================== Status History Management ====================

    /// <summary>
    /// Adds a status change entry to the person's StatusHistory JSON array.
    /// </summary>
    private void AddStatusChangeToHistory(Person person, PersonStatus fromStatus, PersonStatus toStatus, string reason)
    {
        var change = new StatusChangeEntry
        {
            From = fromStatus.ToString(),
            To = toStatus.ToString(),
            Date = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            Reason = reason
        };

        List<StatusChangeEntry> history;
        if (string.IsNullOrEmpty(person.StatusHistory))
        {
            history = new List<StatusChangeEntry> { change };
        }
        else
        {
            try
            {
                history = JsonSerializer.Deserialize<List<StatusChangeEntry>>(person.StatusHistory) ?? new List<StatusChangeEntry>();
                history.Add(change);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to parse StatusHistory JSON for person {PersonId}. Creating new history.", person.ID);
                history = new List<StatusChangeEntry> { change };
            }
        }

        person.StatusHistory = JsonSerializer.Serialize(history);
    }

    /// <summary>
    /// Represents a single status change entry in the StatusHistory JSON.
    /// </summary>
    private class StatusChangeEntry
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }
}
