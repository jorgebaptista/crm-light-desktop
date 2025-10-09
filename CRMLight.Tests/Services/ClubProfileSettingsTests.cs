using CRMLight.Services.Env;
using CRMLight.Core.Models;
using Xunit;

namespace CRMLight.Tests.Services;

public class ClubProfileSettingsTests
{
    [Fact]
    public void DefaultQuotaSemestral_ShouldBe5000Cents()
    {
        // Arrange & Act
        var settings = new ClubProfileSettings();

        // Assert
        Assert.Equal(5000, settings.DefaultQuotaSemestral);
    }

    [Fact]
    public void DefaultQuotaAnual_ShouldBe10000Cents()
    {
        // Arrange & Act
        var settings = new ClubProfileSettings();

        // Assert
        Assert.Equal(10000, settings.DefaultQuotaAnual);
    }

    [Fact]
    public void DefaultQuotaBianual_ShouldBe18000Cents()
    {
        // Arrange & Act
        var settings = new ClubProfileSettings();

        // Assert
        Assert.Equal(18000, settings.DefaultQuotaBianual);
    }

    [Fact]
    public void GetDefaultQuotaAmount_Semestral_ReturnsCorrectAmount()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 5000,
            DefaultQuotaAnual = 10000,
            DefaultQuotaBianual = 18000
        };

        // Act
        var amount = settings.GetDefaultQuotaAmount(TipoQuota.Semestral);

        // Assert
        Assert.Equal(5000, amount);
    }

    [Fact]
    public void GetDefaultQuotaAmount_Anual_ReturnsCorrectAmount()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 5000,
            DefaultQuotaAnual = 10000,
            DefaultQuotaBianual = 18000
        };

        // Act
        var amount = settings.GetDefaultQuotaAmount(TipoQuota.Anual);

        // Assert
        Assert.Equal(10000, amount);
    }

    [Fact]
    public void GetDefaultQuotaAmount_Bianual_ReturnsCorrectAmount()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 5000,
            DefaultQuotaAnual = 10000,
            DefaultQuotaBianual = 18000
        };

        // Act
        var amount = settings.GetDefaultQuotaAmount(TipoQuota.Bianual);

        // Assert
        Assert.Equal(18000, amount);
    }

    [Fact]
    public void GetDefaultQuotaAmount_WithCustomValues_ReturnsCustomAmount()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 4500, // Custom: 45.00€
            DefaultQuotaAnual = 9000,     // Custom: 90.00€
            DefaultQuotaBianual = 16000   // Custom: 160.00€
        };

        // Act & Assert
        Assert.Equal(4500, settings.GetDefaultQuotaAmount(TipoQuota.Semestral));
        Assert.Equal(9000, settings.GetDefaultQuotaAmount(TipoQuota.Anual));
        Assert.Equal(16000, settings.GetDefaultQuotaAmount(TipoQuota.Bianual));
    }

    [Theory]
    [InlineData(5000, 50.00)]
    [InlineData(10000, 100.00)]
    [InlineData(18000, 180.00)]
    [InlineData(0, 0.00)]
    [InlineData(1, 0.01)]
    [InlineData(99, 0.99)]
    public void QuotaAmounts_ConvertCorrectlyToEuros(int cents, decimal expectedEuros)
    {
        // Arrange
        var settings = new ClubProfileSettings { DefaultQuotaSemestral = cents };

        // Act
        var euros = settings.DefaultQuotaSemestral / 100.0m;

        // Assert
        Assert.Equal(expectedEuros, euros);
    }

    [Fact]
    public void GetDefaultQuotaAmount_InvalidQuotaType_ReturnsZero()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 5000,
            DefaultQuotaAnual = 10000,
            DefaultQuotaBianual = 18000
        };

        // Act - Cast an invalid integer to TipoQuota enum (simulating corruption or future enum value)
        var invalidQuotaType = (TipoQuota)999;
        var amount = settings.GetDefaultQuotaAmount(invalidQuotaType);

        // Assert
        Assert.Equal(0, amount);
    }
}
