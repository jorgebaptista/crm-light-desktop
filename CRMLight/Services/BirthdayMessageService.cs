using CRMLight.Core.Models;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services;

public class BirthdayMessageService(IStringLocalizer<CRMLight.Resources.Strings> L, ILogger<BirthdayMessageService>? logger = null)
{
    private const string SubjectKey = "BirthdayEmailSubject";
    private const string BodyKey = "BirthdayEmailBody";

    public string BuildEmailHref(Socio socio)
    {
        if (string.IsNullOrWhiteSpace(socio.Email))
        {
            logger?.LogWarning("Attempted to build birthday email for socio {Nome}, but email is empty", socio.NomeCompleto);
            return string.Empty;
        }

        var subjectTemplate = Preferences.Default.Get(SubjectKey, L["BirthdayEmailSubjectDefault"].Value);
        var bodyTemplate = Preferences.Default.Get(BodyKey, L["BirthdayEmailBodyDefault"].Value);

        var subject = Format(subjectTemplate, socio.NomeCompleto);
        var body = Format(bodyTemplate, socio.NomeCompleto);

        var subjectEnc = Uri.EscapeDataString(subject);
        var bodyEnc = Uri.EscapeDataString(body);
        var href = $"mailto:{socio.Email}?subject={subjectEnc}&body={bodyEnc}";
        logger?.LogDebug("Built birthday email href for socio {Nome}", socio.NomeCompleto);
        return href;
    }

    public string BuildEmailHref(Person person)
    {
        if (string.IsNullOrWhiteSpace(person.Email))
        {
            logger?.LogWarning("Attempted to build birthday email for person {Nome}, but email is empty", person.NomeCompleto);
            return string.Empty;
        }

        var subjectTemplate = Preferences.Default.Get(SubjectKey, L["BirthdayEmailSubjectDefault"].Value);
        var bodyTemplate = Preferences.Default.Get(BodyKey, L["BirthdayEmailBodyDefault"].Value);

        var subject = Format(subjectTemplate, person.NomeCompleto);
        var body = Format(bodyTemplate, person.NomeCompleto);

        var subjectEnc = Uri.EscapeDataString(subject);
        var bodyEnc = Uri.EscapeDataString(body);
        var href = $"mailto:{person.Email}?subject={subjectEnc}&body={bodyEnc}";
        logger?.LogDebug("Built birthday email href for person {Nome}", person.NomeCompleto);
        return href;
    }

    private string Format(string template, string fullName)
    {
        fullName = fullName ?? string.Empty;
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
