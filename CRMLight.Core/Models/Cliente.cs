using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models
{
    public class Cliente
    {
        [Key]
        public int ID { get; set; }

        [Required(ErrorMessage = "O campo Nome Completo é obrigatório.")]
        public string NomeCompleto { get; set; } = string.Empty;

        public string? CartaoCidadao { get; set; }
        public string? NIF { get; set; }
        public DateTime? DataNascimento { get; set; }
        public string? Morada { get; set; }
        public string? Telemovel { get; set; }

        [EmailAddress(ErrorMessage = "O campo Email deve ser um endereço de email válido.")]
        public string? Email { get; set; }

        public string? IBAN { get; set; }
    }
}