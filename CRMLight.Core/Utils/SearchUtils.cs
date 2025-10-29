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

    public static IEnumerable<string> SocioFields(Socio socio) =>
    [
        socio.NomeCompleto ?? string.Empty,
        socio.Email ?? string.Empty,
        socio.Telemovel ?? string.Empty,
        socio.NIF ?? string.Empty,
        socio.CartaoCidadao ?? string.Empty
    ];

    public static IEnumerable<string> ClienteFields(Cliente cliente) =>
    [
        cliente.NomeCompleto ?? string.Empty,
        cliente.Email ?? string.Empty,
        cliente.Telemovel ?? string.Empty,
        cliente.NIF ?? string.Empty,
        cliente.CartaoCidadao ?? string.Empty
    ];

    public static IEnumerable<string> EquipmentItemFields(EquipmentItem item) =>
    [
        item.Name ?? string.Empty
    ];
}