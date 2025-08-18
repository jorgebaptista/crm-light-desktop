using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models
{
    public class EventoTipo
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public string Nome { get; set; } = string.Empty;
    }
}

