using System.ComponentModel.DataAnnotations;

namespace CRMLight.Core.Models
{
    public class EquipmentAttributeDefinition
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;
    }
}

