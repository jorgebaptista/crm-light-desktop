using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMLight.Core.Models
{
    public class EquipmentSaleAttributeValue
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey("Sale")]
        public int SaleId { get; set; }

        public EquipmentSale Sale { get; set; } = null!;

        [ForeignKey("Definition")]
        public int DefinitionId { get; set; }

        public EquipmentAttributeDefinition Definition { get; set; } = null!;

        [Required]
        public string Value { get; set; } = string.Empty;
    }
}