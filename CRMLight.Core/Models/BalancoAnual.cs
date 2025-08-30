using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models
{
    public class BalancoAnual
    {
        [Key]
        public int Ano { get; set; }

        [Required]
        public int TotalEntradas { get; set; }

        [Required]
        public int TotalDespesas { get; set; }

        public int SaldoTotal => TotalEntradas - TotalDespesas;
    }
}