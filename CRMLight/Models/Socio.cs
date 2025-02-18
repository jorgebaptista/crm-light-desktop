namespace CRMLight.Models
{
    public class Socio
    {
        public int Id { get; set; }
        public string NomeCompleto { get; set; } = string.Empty;
        public string CartaoCidadao { get; set; } = string.Empty;
        public string NIF { get; set; } = string.Empty;
        public DateTime DataNascimento { get; set; }
        public string Morada { get; set; } = string.Empty;
        public string Telemovel { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string IBAN { get; set; } = string.Empty;
        public DateTime DataAdesao { get; set; }
        public DateTime DataVencimentoQuotas { get; set; }
        public decimal ValorQuotas { get; set; }
    }
}
