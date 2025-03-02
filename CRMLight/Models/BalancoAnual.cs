using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Models
{
    public class BalancoAnual
    {
        [Key]
        public int Ano { get; set; }

        [Required]
        public int TotalEntradas { get; set; }

        [Required]
        public int TotalDespesas { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public int SaldoTotal { get; set; } // Computed column: TotalEntradas - TotalDespesas
    }
}
