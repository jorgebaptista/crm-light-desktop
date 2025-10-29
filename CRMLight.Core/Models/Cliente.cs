using System.ComponentModel.DataAnnotations;
using CRMLight.Core.Interfaces;

namespace CRMLight.Core.Models
{
    public class Cliente : ISoftDeletable
    {
        [Key]
        public int ID { get; set; }

        [Required(ErrorMessage = "O campo Nome Completo � obrigat�rio.")]
        public string NomeCompleto { get; set; } = string.Empty;

        public string? CartaoCidadao { get; set; }
        public string? NIF { get; set; }
        public DateTime? DataNascimento { get; set; }
        public string? Morada { get; set; }
        public string? Telemovel { get; set; }

        [EmailAddress(ErrorMessage = "O campo Email deve ser um endere�o de email v�lido.")]
        public string? Email { get; set; }

        public string? IBAN { get; set; }

        // ==================== Soft Delete ====================
        
        /// <summary>
        /// Timestamp when this cliente was soft-deleted (null = active).
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Username or identifier of who deleted this cliente.
        /// </summary>
        public string? DeletedBy { get; set; }
    }
}