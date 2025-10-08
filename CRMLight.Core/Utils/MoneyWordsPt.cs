namespace CRMLight.Core.Utils;

public static class MoneyWordsPt
{
    private static readonly string[] Units = ["zero", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove"]; 
    private static readonly string[] Teens = ["dez", "onze", "doze", "treze", "catorze", "quinze", "dezasseis", "dezassete", "dezoito", "dezanove"]; 
    private static readonly string[] Tens = ["", "dez", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa"]; 
    private static readonly string[] Hundreds = ["", "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos"]; 

    public static string ToEurosWords(int cents, bool includeCents = false)
    {
        var euros = Math.Abs(cents) / 100;
        var centsPart = Math.Abs(cents) % 100;

        var euroWords = NumberToWords(euros);
        var euroUnit = euros == 1 ? "euro" : "euros";
        if (!includeCents)
            return $"{Capitalize(euroWords)} {euroUnit}";

        var centWords = centsPart == 0 ? null : NumberToWords(centsPart) + (centsPart == 1 ? " cêntimo" : " cêntimos");
        if (centWords is null)
            return $"{Capitalize(euroWords)} {euroUnit}";

        return $"{Capitalize(euroWords)} {euroUnit} e {centWords}";
    }

    private static string NumberToWords(int n)
    {
        if (n == 0) return Units[0];
        if (n == 100) return "cem";

        var parts = new List<string>();

        if (n >= 1000)
        {
            var thousands = n / 1000;
            n %= 1000;
            if (thousands == 1) parts.Add("mil");
            else parts.Add(NumberToWords(thousands) + " mil");
            if (n > 0) parts.Add("e");
        }

        if (n >= 100)
        {
            var h = n / 100;
            n %= 100;
            parts.Add(Hundreds[h]);
            if (n > 0) parts.Add("e");
        }

        if (n >= 20)
        {
            var t = n / 10;
            n %= 10;
            parts.Add(Tens[t]);
            if (n > 0) parts.Add("e");
        }
        else if (n >= 10)
        {
            parts.Add(Teens[n - 10]);
            n = 0;
        }

        if (n > 0 && n < 10)
        {
            parts.Add(Units[n]);
        }

        return string.Join(' ', parts);
    }

    private static string Capitalize(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return s;
        if (char.IsUpper(s[0])) return s;
        return char.ToUpper(s[0]) + s[1..];
    }
}

