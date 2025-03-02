using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace CRMLight.Models
{
    public class EventoCliente
    {
        [ForeignKey("Evento")]
        public int EventoId { get; set; }
        public Evento Evento { get; set; } = null!;

        [ForeignKey("Cliente")]
        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; } = null!;
    }
}