using CRMLight.Core.Models;

namespace CRMLight.Core.Utils;

public static class SearchUtils
{
    public static IEnumerable<string> PersonFields(Person person) =>
    [
        person.NomeCompleto ?? string.Empty,
        person.Email ?? string.Empty,
        person.Telemovel ?? string.Empty,
        person.NIF ?? string.Empty,
        person.CartaoCidadao ?? string.Empty,
        person.Status.ToString()
    ];

    public static IEnumerable<string> EquipmentItemFields(EquipmentItem item) =>
    [
        item.Name ?? string.Empty
    ];
}