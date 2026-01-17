using CRMLight.Services.GoogleDrive;

namespace CRMLight.Tests;

public class DriveAccessEvaluatorTests
{
    [Theory]
    [InlineData(false, false, DriveAccessBlockReason.Offline)]
    [InlineData(false, true, DriveAccessBlockReason.Offline)]
    [InlineData(true, false, DriveAccessBlockReason.DriveDisconnected)]
    [InlineData(true, true, DriveAccessBlockReason.None)]
    public void GetBlockReason_CombinesConnectivityAndDriveState(bool hasInternet, bool isDriveConnected, DriveAccessBlockReason expected)
    {
        var result = DriveAccessEvaluator.GetBlockReason(hasInternet, isDriveConnected);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(DriveAccessBlockReason.Offline, "offline")]
    [InlineData(DriveAccessBlockReason.DriveDisconnected, "drive")]
    [InlineData(DriveAccessBlockReason.None, "drive")]
    public void GetQueryReason_MapsBlockReasons(DriveAccessBlockReason reason, string expected)
    {
        var result = DriveAccessEvaluator.GetQueryReason(reason);

        Assert.Equal(expected, result);
    }
}
