using Microsoft.Maui.Storage;

namespace CRMLight.Services.Env;

public class ClubProfileSettings
{
    public string ClubName { get; set; } = "Cool Runners Loulé";
    public string Tagline { get; set; } = "Clube desportivo para a promoção da actividade física";
    public string ClubNif { get; set; } = "";
    public string AddressLine1 { get; set; } = "";
    public string AddressLine2 { get; set; } = string.Empty;
    public string CityPostal { get; set; } = "";
    public string DefaultPlace { get; set; } = "Loulé";

    /// <summary>
    /// Starting receipt number for the year (e.g., 80 to match physical invoice book)
    /// </summary>
    public int NextReceiptNumber { get; set; } = 80;
}

public class ClubProfileSettingsStore
{
    private const string Prefix = "ClubProfile_";

    public ClubProfileSettings Get()
    {
        return new ClubProfileSettings
        {
            ClubName = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.ClubName), new ClubProfileSettings().ClubName),
            Tagline = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.Tagline), new ClubProfileSettings().Tagline),
            ClubNif = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.ClubNif), new ClubProfileSettings().ClubNif),
            AddressLine1 = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.AddressLine1), new ClubProfileSettings().AddressLine1),
            AddressLine2 = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.AddressLine2), new ClubProfileSettings().AddressLine2),
            CityPostal = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.CityPostal), new ClubProfileSettings().CityPostal),
            DefaultPlace = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.DefaultPlace), new ClubProfileSettings().DefaultPlace),
            NextReceiptNumber = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.NextReceiptNumber), new ClubProfileSettings().NextReceiptNumber),
        };
    }

    public void Save(ClubProfileSettings s)
    {
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.ClubName), s.ClubName ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.Tagline), s.Tagline ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.ClubNif), s.ClubNif ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.AddressLine1), s.AddressLine1 ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.AddressLine2), s.AddressLine2 ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.CityPostal), s.CityPostal ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.DefaultPlace), s.DefaultPlace ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.NextReceiptNumber), s.NextReceiptNumber);
    }

    public string GetPackagedLogoPath()
    {
        try
        {
            var baseDir = AppContext.BaseDirectory;
            var path = Path.Combine(baseDir, "wwwroot", "coolrunners_logo.png");
            return path;
        }
        catch
        {
            return string.Empty;
        }
    }
}

