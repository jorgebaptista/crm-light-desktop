using System.Globalization;

namespace CRMLight.Core.Utils;

public static class MoneyUtils
{
    public static string FormatEuro(int cents, IFormatProvider? provider = null)
        => FormatEuro(cents / 100.0m, provider);

    public static string FormatEuro(decimal euros, IFormatProvider? provider = null)
    {
        var culture = provider ?? CultureInfo.CurrentCulture;
        return euros.ToString("C2", culture);
    }
}
