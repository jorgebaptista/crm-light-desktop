using CRMLight.Core.Services;

namespace CRMLight.Services.Env;

public class PathRules
{
    public const string RootFolderName = "CRMLight";            // within %LocalAppData%
    public const string AttachmentsFolderName = "attachments";  // local attachments
    public const string ReceiptsFolderName = "receipts";
    public const string AssetsFolderName = "assets";
    public const string ExportsFolderName = "exports";

    private readonly IDatabasePathProvider _dbPathProvider;

    public PathRules(IDatabasePathProvider dbPathProvider)
    {
        _dbPathProvider = dbPathProvider;
    }

    public string GetBaseDir()
    {
        // Align with where DB is placed
        return _dbPathProvider.GetDatabaseDirectory();
    }

    public string GetAttachmentsDir()
    {
        var dir = Path.Combine(GetBaseDir(), AttachmentsFolderName);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public string GetReceiptsDir(int year)
    {
        var dir = Path.Combine(GetAttachmentsDir(), ReceiptsFolderName, year.ToString());
        Directory.CreateDirectory(dir);
        return dir;
    }

    public string GetAssetsDir()
    {
        var dir = Path.Combine(GetAttachmentsDir(), AssetsFolderName);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public string GetExportsDir()
    {
        var dir = Path.Combine(GetAttachmentsDir(), ExportsFolderName);
        Directory.CreateDirectory(dir);
        return dir;
    }
}

