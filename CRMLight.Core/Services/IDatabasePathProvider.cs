namespace CRMLight.Core.Services;

public interface IDatabasePathProvider
{
    string GetDatabaseDirectory();
    string GetDatabasePath();
}

