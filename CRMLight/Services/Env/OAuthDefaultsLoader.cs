using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace CRMLight.Services.Env;

public static class OAuthDefaultsLoader
{
    private const string DefaultsFile = "oauth.defaults.json";

    public static void LoadIfPresent()
    {
        try
        {
            // Load synchronously at startup; ignore errors
            var task = LoadAsync();
            task.GetAwaiter().GetResult();
        }
        catch { /* best-effort */ }
    }

    public static async Task LoadAsync()
    {
        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync(DefaultsFile);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            ms.Position = 0;
            using var doc = await JsonDocument.ParseAsync(ms);
            var root = doc.RootElement;

            string? clientId = null;
            string? clientSecret = null;
            string? redirectUri = null;

            if (root.TryGetProperty("installed", out var installed))
            {
                clientId = installed.TryGetProperty("client_id", out var id) ? id.GetString() : null;
                clientSecret = installed.TryGetProperty("client_secret", out var sec) ? sec.GetString() : null;
                if (installed.TryGetProperty("redirect_uris", out var arr) && arr.ValueKind == JsonValueKind.Array && arr.GetArrayLength() > 0)
                {
                    redirectUri = arr[0].GetString();
                }
            }
            else
            {
                clientId = root.TryGetProperty("client_id", out var id) ? id.GetString() : null;
                clientSecret = root.TryGetProperty("client_secret", out var sec) ? sec.GetString() : null;
                redirectUri = root.TryGetProperty("redirect_uri", out var red) ? red.GetString() : null;
            }

            SetIfMissing("CRMLIGHT_GOOGLE_CLIENT_ID", clientId);
            SetIfMissing("CRMLIGHT_GOOGLE_CLIENT_SECRET", clientSecret);
            SetIfMissing("CRMLIGHT_GOOGLE_REDIRECT_URI", redirectUri);
        }
        catch (FileNotFoundException)
        {
            // no packaged defaults provided
        }
    }

    private static void SetIfMissing(string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
        {
            Environment.SetEnvironmentVariable(key, value, EnvironmentVariableTarget.Process);
        }
    }
}

