using CRMLight.Services.GoogleDrive;

namespace CRMLight.Tests.Services;

public class CloudBackupAccountSwitchTests
{
    [Fact]
    public void IsAccountSwitchDetected_PreviousMissing_ReturnsFalse()
    {
        var result = GoogleDriveBackupService.IsAccountSwitchDetected(null, "user@example.com");

        Assert.False(result);
    }

    [Fact]
    public void IsAccountSwitchDetected_CurrentMissing_ReturnsFalse()
    {
        var result = GoogleDriveBackupService.IsAccountSwitchDetected("user@example.com", null);

        Assert.False(result);
    }

    [Theory]
    [InlineData("", "user@example.com")]
    [InlineData("   ", "user@example.com")]
    [InlineData("user@example.com", "")]
    [InlineData("user@example.com", "   ")]
    public void IsAccountSwitchDetected_EmptyOrWhitespace_ReturnsFalse(string? previousEmail, string? currentEmail)
    {
        var result = GoogleDriveBackupService.IsAccountSwitchDetected(previousEmail, currentEmail);

        Assert.False(result);
    }

    [Fact]
    public void IsAccountSwitchDetected_SameEmailDifferentCase_ReturnsFalse()
    {
        var result = GoogleDriveBackupService.IsAccountSwitchDetected("User@Example.com", "user@example.com");

        Assert.False(result);
    }

    [Fact]
    public void IsAccountSwitchDetected_DifferentEmail_ReturnsTrue()
    {
        var result = GoogleDriveBackupService.IsAccountSwitchDetected("first@example.com", "second@example.com");

        Assert.True(result);
    }
}
