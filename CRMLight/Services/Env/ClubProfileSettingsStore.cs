namespace CRMLight.Services.Env;

public class ClubProfileSettings
{
    public string ClubName { get; set; } = "Cool Runners Loulé";
    public string Tagline { get; set; } = "Clube desportivo para a promoção da actividade física";
    public string ClubNif { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string AddressLine2 { get; set; } = string.Empty;
    public string CityPostal { get; set; } = string.Empty;
    public string DefaultPlace { get; set; } = "Loulé";

    /// <summary>
    /// Starting receipt number for the year (first number to assign)
    /// </summary>
    public int NextReceiptNumber { get; set; } = 1;

    /// <summary>
    /// Default fee amount for Semestral quota (in euro cents, e.g., 1250 = 12.50€)
    /// </summary>
    public int DefaultQuotaSemestral { get; set; } = 1250; // 12.50€

    /// <summary>
    /// Default fee amount for Anual quota (in euro cents, e.g., 2500 = 25.00€)
    /// </summary>
    public int DefaultQuotaAnual { get; set; } = 2500; // 25.00€

    /// <summary>
    /// Default fee amount for Bianual quota (in euro cents, e.g., 5000 = 50.00€)
    /// </summary>
    public int DefaultQuotaBianual { get; set; } = 5000; // 50.00€

    /// <summary>
    /// Gets the default quota amount (in euro cents) for a given quota type
    /// </summary>
    /// <param name="quotaType">The type of quota (Semestral, Anual, or Bianual)</param>
    /// <returns>Default amount in euro cents</returns>
    public int GetDefaultQuotaAmount(CRMLight.Core.Models.TipoQuota quotaType)
    {
        return quotaType switch
        {
            CRMLight.Core.Models.TipoQuota.Semestral => DefaultQuotaSemestral,
            CRMLight.Core.Models.TipoQuota.Anual => DefaultQuotaAnual,
            CRMLight.Core.Models.TipoQuota.Bianual => DefaultQuotaBianual,
            _ => 0
        };
    }
}

public class ClubProfileSettingsStore
{
    private static string Prefix => DatabasePathProvider.AppFolderName + "_ClubProfile_";

    public virtual ClubProfileSettings Get()
    {
        var defaults = new ClubProfileSettings();
        return new ClubProfileSettings
        {
            ClubName = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.ClubName), defaults.ClubName),
            Tagline = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.Tagline), defaults.Tagline),
            ClubNif = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.ClubNif), defaults.ClubNif),
            AddressLine1 = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.AddressLine1), defaults.AddressLine1),
            AddressLine2 = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.AddressLine2), defaults.AddressLine2),
            CityPostal = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.CityPostal), defaults.CityPostal),
            DefaultPlace = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.DefaultPlace), defaults.DefaultPlace),
            NextReceiptNumber = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.NextReceiptNumber), defaults.NextReceiptNumber),
            DefaultQuotaSemestral = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.DefaultQuotaSemestral), defaults.DefaultQuotaSemestral),
            DefaultQuotaAnual = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.DefaultQuotaAnual), defaults.DefaultQuotaAnual),
            DefaultQuotaBianual = Preferences.Default.Get(Prefix + nameof(ClubProfileSettings.DefaultQuotaBianual), defaults.DefaultQuotaBianual),
        };
    }

    public virtual void Save(ClubProfileSettings s)
    {
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.ClubName), s.ClubName ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.Tagline), s.Tagline ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.ClubNif), s.ClubNif ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.AddressLine1), s.AddressLine1 ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.AddressLine2), s.AddressLine2 ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.CityPostal), s.CityPostal ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.DefaultPlace), s.DefaultPlace ?? string.Empty);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.NextReceiptNumber), s.NextReceiptNumber);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.DefaultQuotaSemestral), s.DefaultQuotaSemestral);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.DefaultQuotaAnual), s.DefaultQuotaAnual);
        Preferences.Default.Set(Prefix + nameof(ClubProfileSettings.DefaultQuotaBianual), s.DefaultQuotaBianual);
    }

    public static string GetPackagedLogoPath()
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
