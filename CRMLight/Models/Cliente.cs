using System.ComponentModel.DataAnnotations;

namespace CRMLight.Models
{
    public class Cliente
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public string NomeCompleto { get; set; } = string.Empty;

        public string? CartaoCidadao { get; set; }
        public string? NIF { get; set; }
        public DateTime? DataNascimento { get; set; }
        public string? Morada { get; set; }
        public string? Telemovel { get; set; }

        [EmailAddress]
        public string? Email { get; set; }

        public string? IBAN { get; set; }
    }
}