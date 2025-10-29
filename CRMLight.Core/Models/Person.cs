using System.ComponentModel.DataAnnotations;
using CRMLight.Core.Interfaces;

namespace CRMLight.Core.Models;

/// <summary>
/// Unified model representing both Socios (paying members) and Clientes (non-members).
/// Status field determines current membership level.
/// Replaces separate Socio and Cliente entities.
/// </summary>
public class Person : ISoftDeletable
{
    // ==================== Identity ====================
    
    [Key]
    public int ID { get; set; }

    [Required(ErrorMessage = "O campo Nome Completo é obrigatório.")]
    public string NomeCompleto { get; set; } = string.Empty;

    // ==================== Status & Type ====================
    
    /// <summary>
    /// Current membership status of this person.
    /// Cliente = non-member, Socio = active member, Inactive = former member
    /// </summary>
    [Required]
    public PersonStatus Status { get; set; } = PersonStatus.Cliente;

    /// <summary>
    /// History of status changes (for audit trail).
    /// Stored as JSON: [{"From":"Cliente","To":"Socio","Date":"2025-01-15","Reason":"Joined"}]
    /// </summary>
    public string? StatusHistory { get; set; }

    // ==================== Contact Information ====================
    
    public string? CartaoCidadao { get; set; } = string.Empty;
    public string? NIF { get; set; } = string.Empty;
    public DateTime? DataNascimento { get; set; }
    public string? Morada { get; set; } = string.Empty;
    public string? Telemovel { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "O campo Email deve ser um endereço de email válido.")]
    public string? Email { get; set; } = string.Empty;

    public string? IBAN { get; set; } = string.Empty;

    // ==================== Membership Data (nullable - only for Socios) ====================
    
    /// <summary>
    /// Date when person became a Socio (first time).
    /// Preserved even if they downgrade to Cliente later.
    /// </summary>
    public DateTime? DataAdesao { get; set; }

    /// <summary>
    /// Current quota due date (null if not active Socio).
    /// </summary>
    public DateTime? DataVencimentoQuotas { get; set; }

    /// <summary>
    /// Quota type (Semestral/Anual/Bianual).
    /// Null if Status != Socio.
    /// </summary>
    public TipoQuota? TipoQuota { get; set; }

    /// <summary>
    /// Custom quota amount in cents (overrides default).
    /// Null = use default amount for TipoQuota.
    /// </summary>
    public int? ValorQuotas { get; set; }

    /// <summary>
    /// Date when person's Socio status was last suspended/downgraded.
    /// Used to show "recently expired" members.
    /// </summary>
    public DateTime? DataSuspensao { get; set; }

    // ==================== Soft Delete ====================
    
    /// <summary>
    /// Timestamp when this person was soft-deleted (null = active).
    /// </summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Username or identifier of who deleted this person.
    /// </summary>
    public string? DeletedBy { get; set; }

    // ==================== Audit ====================
    
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedUtc { get; set; }

    // ==================== Helper Properties ====================

    /// <summary>
    /// Returns true if this person is currently an active Socio.
    /// </summary>
    public bool IsSocio => Status == PersonStatus.Socio;

    /// <summary>
    /// Returns true if this person is a Cliente (never was a member or downgraded).
    /// </summary>
    public bool IsCliente => Status == PersonStatus.Cliente;

    /// <summary>
    /// Returns true if this person is an inactive former member.
    /// </summary>
    public bool IsInactive => Status == PersonStatus.Inactive;

    /// <summary>
    /// Returns true if quota is overdue (only relevant for Socios).
    /// </summary>
    public bool IsQuotaOverdue => IsSocio && 
                                   DataVencimentoQuotas.HasValue && 
                                   DataVencimentoQuotas.Value < DateTime.Today;

    /// <summary>
    /// Days overdue (negative if not overdue or not a Socio).
    /// </summary>
    public int DaysOverdue => IsQuotaOverdue 
        ? (DateTime.Today - DataVencimentoQuotas!.Value).Days 
        : 0;
}
