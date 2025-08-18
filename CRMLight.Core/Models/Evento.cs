using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models
{
    public class Evento
    {
        [Key]
        public int ID { get; set; }

        [Required(ErrorMessage = "O campo Nome de Evento é obrigatório.")]
        public string NomeEvento { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo Tipo de Evento é obrigatório.")]
        public string TipoEvento { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo Data do Evento é obrigatório.")]
        public DateTime DataEvento { get; set; }

        [Required(ErrorMessage = "O campo Preço Sócio é obrigatório.")]
        public int PrecoSocio { get; set; }

        [Required(ErrorMessage = "O campo Preço Cliente é obrigatório.")]
        public int PrecoCliente { get; set; }

        public List<EventoSocio> EventoSocios { get; set; } = [];
        public List<EventoCliente> EventoClientes { get; set; } = [];
    }
}
