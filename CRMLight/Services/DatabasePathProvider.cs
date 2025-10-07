using CRMLight.Core.Services;

namespace CRMLight.Services;

public class DatabasePathProvider : IDatabasePathProvider
{
    private const string AppFolderName = "CRMLight";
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

