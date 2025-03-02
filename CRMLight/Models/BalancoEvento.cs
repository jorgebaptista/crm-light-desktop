using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Models
{
    public class BalancoEvento
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey("Evento")]
        public int EventoId { get; set; }
        public Evento Evento { get; set; } = null!;

        [Required]
        public int Entradas { get; set; }

        [Required]
        public int Despesas { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public int SaldoTotal { get; set; } // Computed column: Entradas - Despesas
    }
}
