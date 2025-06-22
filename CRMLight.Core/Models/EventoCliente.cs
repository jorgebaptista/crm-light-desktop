using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models
{
    public class EventoCliente
    {
        [Key]
        [ForeignKey("Evento")]
        public int EventoId { get; set; }

        public Evento Evento { get; set; } = null!;

        [Key]
        [ForeignKey("Cliente")]
        public int ClienteId { get; set; }

        public Cliente Cliente { get; set; } = null!;
    }
}