using CRMLight.Core.Services;

namespace CRMLight.Services;

public class DatabasePathProvider : IDatabasePathProvider
{
    public static bool IsDemo { get; } = Environment.GetEnvironmentVariable("CRMLIGHT_DEMO") == "1";
    public static string AppFolderName => IsDemo ? "CRMLightDemo" : "CRMLightDesktop";
    private const string DatabaseFileName = "CRMLight.db";

    public string GetDatabaseDirectory()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public string GetDatabasePath()
    {
        return Path.Combine(GetDatabaseDirectory(), DatabaseFileName);
    }
}
