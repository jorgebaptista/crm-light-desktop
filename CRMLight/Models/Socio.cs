using System.ComponentModel.DataAnnotations;


namespace CRMLight.Models
{
    public class Socio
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

        public TipoQuota TipoQuota { get; set; } = TipoQuota.Anual;

        public int? ValorQuotas { get; set; } // Stored in cents
    }
}