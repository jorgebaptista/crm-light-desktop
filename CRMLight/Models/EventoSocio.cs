using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace CRMLight.Models
{
    public class EventoSocio
    {
        [Key]
        [Column(Order = 0)]
        [ForeignKey("Evento")]
        public int EventoId { get; set; }
        public Evento Evento { get; set; } = null!;

        [Key]
        [Column(Order = 1)]
        [ForeignKey("Socio")]
        public int SocioId { get; set; }
        public Socio Socio { get; set; } = null!;
    }
}