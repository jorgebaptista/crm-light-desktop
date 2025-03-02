using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace CRMLight.Models
{
    public class EventoCliente
    {
        [Key]
        [Column(Order = 0)]
        [ForeignKey("Evento")]
        public int EventoId { get; set; }
        public Evento Evento { get; set; } = null!;

        [Key]
        [Column(Order = 1)]
        [ForeignKey("Cliente")]
        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; } = null!;
    }
}