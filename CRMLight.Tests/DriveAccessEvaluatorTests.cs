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
}

