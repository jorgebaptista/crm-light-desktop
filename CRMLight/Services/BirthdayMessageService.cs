using CRMLight.Core.Models;
using Microsoft.Extensions.Localization;
using Microsoft.Maui.Storage;

namespace CRMLight.Services;

public class BirthdayMessageService(IStringLocalizer<CRMLight.Resources.Strings> L)
{
    private const string SubjectKey = "BirthdayEmailSubject";
    private const string BodyKey = "BirthdayEmailBody";

    private static readonly string DefaultSubjectPt = "Feliz aniversário, {PrimeiroNome}!";
    private static readonly string DefaultBodyPt =
        "Olá {PrimeiroNome},\n\nMuitos parabéns! Esperamos que tenhas um dia fantástico.\n\nCumprimentos,\n{Clube}";

    public string BuildEmailHref(Socio socio)
    {
        if (string.IsNullOrWhiteSpace(socio.Email)) return string.Empty;

        var subjectTemplate = Preferences.Default.Get(SubjectKey, DefaultSubjectPt);
        var bodyTemplate = Preferences.Default.Get(BodyKey, DefaultBodyPt);

        var subject = Format(subjectTemplate, socio);
        var body = Format(bodyTemplate, socio);

        var subjectEnc = Uri.EscapeDataString(subject);
        var bodyEnc = Uri.EscapeDataString(body);
        return $"mailto:{socio.Email}?subject={subjectEnc}&body={bodyEnc}";
    }

    private string Format(string template, Socio socio)
    {
        var fullName = socio.NomeCompleto ?? string.Empty;
        var firstName = ExtractFirstName(fullName);
        var clubName = L["BrandName"];

        return template
            // English placeholders
            .Replace("{FirstName}", firstName)
            .Replace("{FullName}", fullName)
            .Replace("{ClubName}", clubName)
            // Portuguese placeholders
            .Replace("{PrimeiroNome}", firstName)
            .Replace("{NomeCompleto}", fullName)
            .Replace("{Clube}", clubName);
    }

    private static string ExtractFirstName(string fullName)
    {
        var name = (fullName ?? string.Empty).Trim();
        var space = name.IndexOf(' ');
        return space > 0 ? name[..space] : name;
    }
}

