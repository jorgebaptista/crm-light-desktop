namespace CRMLight.Services.Env;

public class ClubProfileOptions
{
    public string ClubName { get; set; } =
        Environment.GetEnvironmentVariable("CRMLIGHT_CLUB_NAME") ?? "Cool Runners Loulé";

    public string ClubNif { get; set; } =
        Environment.GetEnvironmentVariable("CRMLIGHT_CLUB_NIF") ?? string.Empty;

    public string AddressLine1 { get; set; } =
        Environment.GetEnvironmentVariable("CRMLIGHT_CLUB_ADDR1") ?? string.Empty;

    public string AddressLine2 { get; set; } =
        Environment.GetEnvironmentVariable("CRMLIGHT_CLUB_ADDR2") ?? string.Empty;

    public string CityPostal { get; set; } =
        Environment.GetEnvironmentVariable("CRMLIGHT_CLUB_CITY_POSTAL") ?? string.Empty;

    public string DefaultPlace { get; set; } =
        Environment.GetEnvironmentVariable("CRMLIGHT_DEFAULT_PLACE") ?? "Loulé";
}

