using System.ComponentModel.DataAnnotations;

namespace CRMLight.Models
{
    public class Evento
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public string TipoEvento { get; set; } = string.Empty;

        [Required]
        public DateTime DataEvento { get; set; }

        [Required]
        public int PrecoSocio { get; set; } // Stored in cents

        [Required]
        public int PrecoCliente { get; set; } // Stored in cents

        public List<EventoSocio> EventoSocios { get; set; } = [];
        public List<EventoCliente> EventoClientes { get; set; } = [];
    }
}