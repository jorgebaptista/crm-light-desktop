using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models
{
    public class EventoSocio
    {
        [Key]
        [ForeignKey("Evento")]
        public int EventoId { get; set; }

        public Evento Evento { get; set; } = null!;

        [Key]
        [ForeignKey("Socio")]
        public int SocioId { get; set; }

        public Socio Socio { get; set; } = null!;
    }
}