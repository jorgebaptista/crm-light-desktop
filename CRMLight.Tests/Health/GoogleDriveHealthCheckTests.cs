using CRMLight.Core.Health;
using CRMLight.Core.Services;
using CRMLight.Services.GoogleDrive;
using CRMLight.Services.Health;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CRMLight.Tests.Health;

public class GoogleDriveHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_ReturnsHealthy_WhenConnectedAndNoErrors()
    {
        // Arrange
        var mockService = new Mock<ICloudBackupService>();
        mockService.Setup(s => s.IsConnected).Returns(true);
        mockService.Setup(s => s.CurrentStatus).Returns(new CloudBackupStatus(
            CloudBackupConnectionState.Connected,
            CloudBackupSyncState.Idle,
            DateTime.UtcNow.AddMinutes(-10),
            false,
            null,
            null,
            null,
            null,
            0,
            0,
            0));

        var healthCheck = new GoogleDriveHealthCheck(mockService.Object, NullLogger<GoogleDriveHealthCheck>.Instance);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        Assert.Equal(HealthStatus.Healthy, result.Status);
        Assert.Contains("functioning", result.Description, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(result.Data);
        Assert.True((bool)result.Data!["is_connected"]);
    }

    [Fact]
    public async Task CheckHealthAsync_ReturnsDegraded_WhenDisconnected()
    {
        // Arrange
        var mockService = new Mock<ICloudBackupService>();
        mockService.Setup(s => s.IsConnected).Returns(false);
        mockService.Setup(s => s.CurrentStatus).Returns(new CloudBackupStatus(
            CloudBackupConnectionState.Disconnected,
            CloudBackupSyncState.Idle,
            null,
            false,
            null,
            null,
            null,
            null,
            0,
            0,
            0));

        var healthCheck = new GoogleDriveHealthCheck(mockService.Object, NullLogger<GoogleDriveHealthCheck>.Instance);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("not connected", result.Description, StringComparison.OrdinalIgnoreCase);
        Assert.False((bool)result.Data!["is_connected"]);
    }

    [Fact]
    public async Task CheckHealthAsync_ReturnsDegraded_WhenConsecutiveFailures()
    {
        // Arrange
        var mockService = new Mock<ICloudBackupService>();
        mockService.Setup(s => s.IsConnected).Returns(true);
        mockService.Setup(s => s.CurrentStatus).Returns(new CloudBackupStatus(
            CloudBackupConnectionState.Connected,
            CloudBackupSyncState.Error,
            DateTime.UtcNow.AddHours(-2),
            false,
            "Upload failed",
            null,
            DateTime.UtcNow.AddHours(-2),
            null,
            5,
            0,
            0));

        var healthCheck = new GoogleDriveHealthCheck(mockService.Object, NullLogger<GoogleDriveHealthCheck>.Instance);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("consecutive failures", result.Description, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(5, result.Data!["consecutive_failures"]);
        Assert.Equal("Upload failed", result.Data["last_error"]);
    }

    [Fact]
    public async Task CheckHealthAsync_ReturnsDegraded_WhenBackupStale()
    {
        // Arrange
        var mockService = new Mock<ICloudBackupService>();
        mockService.Setup(s => s.IsConnected).Returns(true);
        mockService.Setup(s => s.CurrentStatus).Returns(new CloudBackupStatus(
            CloudBackupConnectionState.Connected,
            CloudBackupSyncState.Idle,
            DateTime.UtcNow.AddHours(-30), // More than 24 hours ago
            false,
            null,
            null,
            null,
            null,
            0,
            0,
            0));

        var healthCheck = new GoogleDriveHealthCheck(mockService.Object, NullLogger<GoogleDriveHealthCheck>.Instance);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("hours ago", result.Description, StringComparison.OrdinalIgnoreCase);
        Assert.True(result.Data!.ContainsKey("last_backup_ago_minutes"));
    }

    [Fact]
    public async Task CheckHealthAsync_IncludesPerformanceMetrics()
    {
        // Arrange
        var mockService = new Mock<ICloudBackupService>();
        mockService.Setup(s => s.IsConnected).Returns(true);
        mockService.Setup(s => s.CurrentStatus).Returns(new CloudBackupStatus(
            CloudBackupConnectionState.Connected,
            CloudBackupSyncState.Idle,
            DateTime.UtcNow.AddMinutes(-5),
            false,
            null,
            null,
            null,
            null,
            0,
            0,
            0));

        var healthCheck = new GoogleDriveHealthCheck(mockService.Object, NullLogger<GoogleDriveHealthCheck>.Instance);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        Assert.True(result.Duration > TimeSpan.Zero);
        Assert.True(result.Data!.ContainsKey("response_time_ms"));
    }

    [Fact]
    public void Name_ReturnsGoogleDrive()
    {
        // Arrange
        var mockService = new Mock<ICloudBackupService>();
        var healthCheck = new GoogleDriveHealthCheck(mockService.Object, NullLogger<GoogleDriveHealthCheck>.Instance);

        // Act
        var name = healthCheck.Name;

        // Assert
        Assert.Equal("GoogleDrive", name);
    }

    [Fact]
    public async Task CheckHealthAsync_ReturnsUnhealthy_WhenExceptionThrown()
    {
        // Arrange
        var mockService = new Mock<ICloudBackupService>();
        mockService.Setup(s => s.IsConnected).Throws(new InvalidOperationException("Service error"));

        var healthCheck = new GoogleDriveHealthCheck(mockService.Object, NullLogger<GoogleDriveHealthCheck>.Instance);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Contains("failed", result.Description, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(result.Exception);
    }
}
