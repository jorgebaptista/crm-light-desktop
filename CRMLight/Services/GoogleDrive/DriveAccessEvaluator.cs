namespace CRMLight.Services.GoogleDrive;

public enum DriveAccessBlockReason
{
    None,
    Offline,
    DriveDisconnected
}

public static class DriveAccessEvaluator
{
    public static DriveAccessBlockReason GetBlockReason(bool hasInternet, bool isDriveConnected)
    {
        if (!hasInternet)
        {
            return DriveAccessBlockReason.Offline;
        }

        if (!isDriveConnected)
        {
            return DriveAccessBlockReason.DriveDisconnected;
        }

        return DriveAccessBlockReason.None;
    }

    public static string GetQueryReason(DriveAccessBlockReason reason)
    {
        return reason == DriveAccessBlockReason.Offline ? "offline" : "drive";
    }
}
