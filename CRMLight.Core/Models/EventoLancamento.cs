using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models
{
    public class EventoLancamento
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey("Evento")]
        public int EventoId { get; set; }

        public Evento Evento { get; set; } = null!;

        [Required]
        public string Nome { get; set; } = string.Empty;

        public string? Detalhes { get; set; }

        // Monetary values in cents
        public int Receita { get; set; }
        public int Despesa { get; set; }
    }
}

