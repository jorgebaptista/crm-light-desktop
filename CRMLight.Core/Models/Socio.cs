using System.ComponentModel.DataAnnotations;
using CRMLight.Core.Interfaces;

namespace CRMLight.Core.Models
{
    public class Socio : ISoftDeletable
    {
        [Key]
        public int ID { get; set; }

        [Required(ErrorMessage = "O campo Nome Completo é obrigatório.")]
        public string NomeCompleto { get; set; } = string.Empty;

        public string? CartaoCidadao { get; set; } = string.Empty;
        public string? NIF { get; set; } = string.Empty;
        public DateTime? DataNascimento { get; set; }
        public string? Morada { get; set; } = string.Empty;
        public string? Telemovel { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "O campo Email deve ser um endereço de email válido.")]
        public string? Email { get; set; } = string.Empty;

        public string? IBAN { get; set; } = string.Empty;
        public DateTime? DataAdesao { get; set; }
        public DateTime? DataVencimentoQuotas { get; set; }

        public TipoQuota TipoQuota { get; set; } = TipoQuota.Semestral;

        public int? ValorQuotas { get; set; }

        // ==================== Soft Delete ====================
        
        /// <summary>
        /// Timestamp when this socio was soft-deleted (null = active).
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Username or identifier of who deleted this socio.
        /// </summary>
        public string? DeletedBy { get; set; }
    }
}