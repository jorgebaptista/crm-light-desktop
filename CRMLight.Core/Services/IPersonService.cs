using CRMLight.Core.Models;

namespace CRMLight.Core.Services;

/// <summary>
/// Interface for PersonService operations.
/// Defines CRUD operations, status management (promotion/demotion), and filtering for Person entities.
/// </summary>
public interface IPersonService
{
    // ==================== CRUD Operations ====================
    
    Task<List<Person>> GetAllPersonsAsync();
    Task<Person?> GetPersonByIdAsync(int id);
    Task<Person?> GetPersonByIdUntrackedAsync(int id);
    Task<Person> AddPersonAsync(Person person);
    Task<(Person person, bool wasUpdated)> UpdatePersonAsync(Person person);
    Task<Person?> DeletePersonAsync(int id);

    // ==================== Status-Based Filtering ====================
    
    Task<List<Person>> GetActiveMembersAsync();
    Task<List<Person>> GetClientesAsync();
    Task<List<Person>> GetInactiveMembersAsync();
    Task<List<Person>> GetRecentlyInactiveMembersAsync(int daysThreshold = 90);
    Task<List<Person>> GetOverdueMembersAsync();

    // ==================== Status Management (Promotion/Demotion) ====================
    
    Task<Person> PromoteToSocioAsync(int personId, DateTime dataAdesao, TipoQuota tipoQuota, int? valorQuotasCustom = null);
    Task<Person> DemoteToClienteAsync(int personId, string reason);
    Task<Person> DemoteToInactiveAsync(int personId, string reason);
    Task<List<Person>> AutoDemoteOverdueMembersAsync(int gracePeriodDays = 30);

    // ==================== Quota Management ====================
    
    Task<Person> RollbackQuotaPeriodAndSaveAsync(Person person, TipoQuota? quotaType = null);
}
