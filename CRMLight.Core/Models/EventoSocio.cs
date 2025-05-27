using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Models
{
    public class EventoSocio
    {
        [ForeignKey("Evento")]
        public int EventoId { get; set; }

        public Evento Evento { get; set; } = null!;

        [ForeignKey("Socio")]
        public int SocioId { get; set; }

        public Socio Socio { get; set; } = null!;
    }
}

