using CRMLight.Core.Models;

namespace CRMLight.Core.Utils;

public static class SearchUtils
{
    public static IEnumerable<string> SocioFields(Socio socio)
        => new[]
        {
            socio.NomeCompleto ?? string.Empty,
            socio.Email ?? string.Empty,
            socio.Telemovel ?? string.Empty,
            socio.NIF ?? string.Empty,
            socio.CartaoCidadao ?? string.Empty
        };

    public static IEnumerable<string> ClienteFields(Cliente cliente)
        => new[]
        {
            cliente.NomeCompleto ?? string.Empty,
            cliente.Email ?? string.Empty,
            cliente.Telemovel ?? string.Empty,
            cliente.NIF ?? string.Empty,
            cliente.CartaoCidadao ?? string.Empty
        };

    public static IEnumerable<string> EquipmentItemFields(EquipmentItem item)
        => new[]
        {
            item.Name ?? string.Empty,
            item.Sku ?? string.Empty
        };
}
