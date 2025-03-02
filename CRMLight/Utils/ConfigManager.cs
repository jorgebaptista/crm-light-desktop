using Microsoft.Extensions.Configuration;
using System.Diagnostics;
using System.Text.Json;

namespace CRMLight.Utils
{
    public static class ConfigManager
    {
        private const string ConfigFileName = "appsettings.json";

        private static readonly string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "CRMLight", ConfigFileName
            );

        private static readonly JsonSerializerOptions JsonSerializerOptions = new() { WriteIndented = true };

        public static IConfiguration LoadConfiguration()
        {
            EnsureConfigExists();

            return new ConfigurationBuilder()
                .SetBasePath(Path.GetDirectoryName(ConfigPath)!)
                .AddJsonFile(ConfigPath, optional: true, reloadOnChange: true)
                .Build();
        }

        public static string GetConnectionString()
        {
            var config = LoadConfiguration();
            string? connectionString = config.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                // TODO: log this warning later into a log file
                Debug.Fail("⚠ Warning: DefaultConnection is missing in appsettings.json. Using fallback.");
                connectionString = $"Data Source={Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "CRMLight", "CRMLight.db")}";
            }

            return connectionString;
        }

        private static void EnsureConfigExists()
        {
            string configFolder = Path.GetDirectoryName(ConfigPath)!;

            if (!Directory.Exists(configFolder))
            {
                Directory.CreateDirectory(configFolder);
            }

            if (!File.Exists(ConfigPath))
            {
                var defaultConfig = new
                {
                    ConnectionStrings = new
                    {
                        DefaultConnection = "Data Source=CRMLight.db"
                    }
                };

                string json = JsonSerializer.Serialize(defaultConfig, JsonSerializerOptions);
                File.WriteAllText(ConfigPath, json);
            }
        }
    }
}