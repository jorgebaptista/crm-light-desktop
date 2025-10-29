using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

/// <summary>
/// Unified ViewModel for Person entities (replaces SociosViewModel and ClientesViewModel).
/// Provides filtering by PersonStatus (Socio, Cliente, Inactive) and common operations.
/// </summary>
public class PersonsViewModel : INotifyPropertyChanged
{
    private readonly PersonService _personService;
    public event PropertyChangedEventHandler? PropertyChanged;

    public static Func<DateTime> TodayProvider { get; set; } = () => DateTime.Today;

    public PersonsViewModel(PersonService personService)
    {
        _personService = personService;
    }

    // ==================== Data Properties ====================

    private List<Person> _allPersons = [];
    /// <summary>
    /// All persons (all statuses). Used as source for filtering.
    /// </summary>
    public List<Person> AllPersons
    {
        get => _allPersons;
        private set
        {
            _allPersons = value;
            OnPropertyChanged();
        }
    }

    private List<Person> _personsFiltered = [];
    /// <summary>
    /// Filtered list based on current StatusFilter and search criteria.
    /// This is what the UI should bind to.
    /// </summary>
    public List<Person> PersonsFiltered
    {
        get => _personsFiltered;
        private set
        {
            _personsFiltered = value;
            OnPropertyChanged();
        }
    }

    // ==================== Filter Properties ====================

    private PersonStatus? _statusFilter = null;
    /// <summary>
    /// Current status filter. Null = show all statuses.
    /// </summary>
    public PersonStatus? StatusFilter
    {
        get => _statusFilter;
        set
        {
            if (_statusFilter == value) return;
            _statusFilter = value;
            OnPropertyChanged();
            ApplyFilter();
        }
    }

    private bool _showBirthdaysThisWeek = false;
    /// <summary>
    /// Filter to show only persons with birthdays in the current week.
    /// </summary>
    public bool ShowBirthdaysThisWeek
    {
        get => _showBirthdaysThisWeek;
        set
        {
            if (_showBirthdaysThisWeek == value) return;
            _showBirthdaysThisWeek = value;
            OnPropertyChanged();
            ApplyFilter();
        }
    }

    private bool _showOverdueQuotas = false;
    /// <summary>
    /// Filter to show only active Socios with overdue quotas.
    /// </summary>
    public bool ShowOverdueQuotas
    {
        get => _showOverdueQuotas;
        set
        {
            if (_showOverdueQuotas == value) return;
            _showOverdueQuotas = value;
            OnPropertyChanged();
            ApplyFilter();
        }
    }

    private bool _showRecentlyInactive = false;
    /// <summary>
    /// Filter to show only recently inactive persons (within last 90 days).
    /// </summary>
    public bool ShowRecentlyInactive
    {
        get => _showRecentlyInactive;
        set
        {
            if (_showRecentlyInactive == value) return;
            _showRecentlyInactive = value;
            OnPropertyChanged();
            ApplyFilter();
        }
    }

    // ==================== Data Loading ====================

    /// <summary>
    /// Loads all persons from database and applies current filters.
    /// </summary>
    public async Task LoadPersonsAsync()
    {
        AllPersons = await _personService.GetAllPersonsAsync();
        ApplyFilter();
    }

    /// <summary>
    /// Loads only active members (Status = Socio).
    /// </summary>
    public async Task LoadActiveMembersAsync()
    {
        AllPersons = await _personService.GetActiveMembersAsync();
        StatusFilter = PersonStatus.Socio;
        ApplyFilter();
    }

    /// <summary>
    /// Loads all members (Socios + Inactive) - for Socios page to show both active and suspended.
    /// </summary>
    public async Task LoadAllMembersAsync()
    {
        AllPersons = await _personService.GetAllMembersAsync();
        StatusFilter = null; // Show both Socios and Inactive
        ApplyFilter();
    }

    /// <summary>
    /// Loads only clientes (Status = Cliente).
    /// </summary>
    public async Task LoadClientesAsync()
    {
        AllPersons = await _personService.GetClientesAsync();
        StatusFilter = PersonStatus.Cliente;
        ApplyFilter();
    }

    /// <summary>
    /// Loads only inactive members (Status = Inactive).
    /// </summary>
    public async Task LoadInactiveMembersAsync()
    {
        AllPersons = await _personService.GetInactiveMembersAsync();
        StatusFilter = PersonStatus.Inactive;
        ApplyFilter();
    }

    // ==================== CRUD Operations ====================

    /// <summary>
    /// Adds a new person to the database and reloads the list.
    /// </summary>
    public async Task AddPersonAsync(Person person)
    {
        await _personService.AddPersonAsync(person);
        await LoadPersonsAsync();
    }

    /// <summary>
    /// Updates an existing person in the database and reloads the list.
    /// </summary>
    public async Task<(Person person, bool wasUpdated)> UpdatePersonAsync(Person person)
    {
        var result = await _personService.UpdatePersonAsync(person);
        await LoadPersonsAsync();
        return result;
    }

    /// <summary>
    /// Soft-deletes a person (sets DeletedAt timestamp) and reloads the list.
    /// </summary>
    public async Task DeletePersonAsync(int personId)
    {
        await _personService.DeletePersonAsync(personId);
        await LoadPersonsAsync();
    }

    /// <summary>
    /// Retrieves a specific person by ID (without reloading the full list).
    /// </summary>
    public async Task<Person?> GetPersonByIdAsync(int id)
    {
        return await _personService.GetPersonByIdAsync(id);
    }

    // ==================== Status Management ====================

    /// <summary>
    /// Promotes a Cliente to active Socio status.
    /// </summary>
    public async Task<Person> PromoteToSocioAsync(
        int personId,
        DateTime dataAdesao,
        TipoQuota tipoQuota,
        int? valorQuotasCustom = null)
    {
        var person = await _personService.PromoteToSocioAsync(personId, dataAdesao, tipoQuota, valorQuotasCustom);
        await LoadPersonsAsync();
        return person;
    }

    /// <summary>
    /// Demotes a Socio to Cliente status (stops paying quotas).
    /// </summary>
    public async Task<Person> DemoteToClienteAsync(int personId, string reason)
    {
        var person = await _personService.DemoteToClienteAsync(personId, reason);
        await LoadPersonsAsync();
        return person;
    }

    /// <summary>
    /// Marks a Socio as Inactive (quota expired, not renewed).
    /// </summary>
    public async Task<Person> DemoteToInactiveAsync(int personId, string reason)
    {
        var person = await _personService.DemoteToInactiveAsync(personId, reason);
        await LoadPersonsAsync();
        return person;
    }

    // ==================== Filtering Logic ====================

    /// <summary>
    /// Applies all active filters to the AllPersons list and updates PersonsFiltered.
    /// </summary>
    public void ApplyFilter()
    {
        var today = TodayProvider();
        IEnumerable<Person> filtered = AllPersons;

        // Apply status filter
        if (StatusFilter.HasValue)
        {
            filtered = filtered.Where(p => p.Status == StatusFilter.Value);
        }

        // Apply birthday filter
        if (ShowBirthdaysThisWeek)
        {
            filtered = filtered.Where(p => p.DataNascimento.HasValue &&
                CRMLight.Core.Utils.DateUtils.IsBirthdayInCurrentWeek(p.DataNascimento!.Value, today));
        }

        // Apply overdue quota filter (only for Socios)
        if (ShowOverdueQuotas)
        {
            filtered = filtered.Where(p => p.Status == PersonStatus.Socio && p.IsQuotaOverdue);
        }

        // Apply recently inactive filter
        if (ShowRecentlyInactive)
        {
            var cutoff = DateTime.UtcNow.AddDays(-90);
            filtered = filtered.Where(p => p.Status == PersonStatus.Inactive &&
                p.DataSuspensao.HasValue &&
                p.DataSuspensao.Value >= cutoff);
        }

        PersonsFiltered = filtered.OrderBy(p => p.NomeCompleto).ToList();
    }

    // ==================== Helper Methods ====================

    /// <summary>
    /// Gets count of persons by status in the current AllPersons list.
    /// </summary>
    public int GetCountByStatus(PersonStatus status)
    {
        return AllPersons.Count(p => p.Status == status);
    }

    /// <summary>
    /// Gets count of overdue members (Status=Socio with expired quota).
    /// </summary>
    public int GetOverdueCount()
    {
        return AllPersons.Count(p => p.Status == PersonStatus.Socio && p.IsQuotaOverdue);
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
