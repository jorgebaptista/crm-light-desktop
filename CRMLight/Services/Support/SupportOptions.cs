namespace CRMLight.Services.Support;

public class SupportOptions
{
    public string SupportEmail { get; set; } = GetSupportEmail();

    private static string GetSupportEmail()
    {
        var value = Environment.GetEnvironmentVariable("CRMLIGHT_SUPPORT_EMAIL");
        return string.IsNullOrWhiteSpace(value) ? "support@example.invalid" : value.Trim();
    }
}

