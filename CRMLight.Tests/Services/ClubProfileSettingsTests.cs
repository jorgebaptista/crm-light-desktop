using CRMLight.Services.Env;
using CRMLight.Core.Models;
using Xunit;

namespace CRMLight.Tests.Services;

public class ClubProfileSettingsTests
{
    [Fact]
    public void DefaultQuotaSemestral_ShouldBe1250Cents()
    {
        // Arrange & Act
        var settings = new ClubProfileSettings();

        // Assert - €12.50
        Assert.Equal(1250, settings.DefaultQuotaSemestral);
    }

    [Fact]
    public void DefaultQuotaAnual_ShouldBe2500Cents()
    {
        // Arrange & Act
        var settings = new ClubProfileSettings();

        // Assert - €25.00
        Assert.Equal(2500, settings.DefaultQuotaAnual);
    }

    [Fact]
    public void DefaultQuotaBianual_ShouldBe5000Cents()
    {
        // Arrange & Act
        var settings = new ClubProfileSettings();

        // Assert - €50.00
        Assert.Equal(5000, settings.DefaultQuotaBianual);
    }

    [Fact]
    public void GetDefaultQuotaAmount_Semestral_ReturnsCorrectAmount()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 1250,
            DefaultQuotaAnual = 2500,
            DefaultQuotaBianual = 5000
        };

        // Act
        var amount = settings.GetDefaultQuotaAmount(TipoQuota.Semestral);

        // Assert
        Assert.Equal(1250, amount);
    }

    [Fact]
    public void GetDefaultQuotaAmount_Anual_ReturnsCorrectAmount()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 1250,
            DefaultQuotaAnual = 2500,
            DefaultQuotaBianual = 5000
        };

        // Act
        var amount = settings.GetDefaultQuotaAmount(TipoQuota.Anual);

        // Assert
        Assert.Equal(2500, amount);
    }

    [Fact]
    public void GetDefaultQuotaAmount_Bianual_ReturnsCorrectAmount()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 1250,
            DefaultQuotaAnual = 2500,
            DefaultQuotaBianual = 5000
        };

        // Act
        var amount = settings.GetDefaultQuotaAmount(TipoQuota.Bianual);

        // Assert
        Assert.Equal(5000, amount);
    }

    [Fact]
    public void GetDefaultQuotaAmount_WithCustomValues_ReturnsCustomAmount()
    {
        // Arrange
        var settings = new ClubProfileSettings
        {
            DefaultQuotaSemestral = 1500, // Custom: 15.00€
            DefaultQuotaAnual = 3000,     // Custom: 30.00€
            DefaultQuotaBianual = 6000    // Custom: 60.00€
        };

        // Act & Assert
        Assert.Equal(1500, settings.GetDefaultQuotaAmount(TipoQuota.Semestral));
        Assert.Equal(3000, settings.GetDefaultQuotaAmount(TipoQuota.Anual));
        Assert.Equal(6000, settings.GetDefaultQuotaAmount(TipoQuota.Bianual));
    }

    [Theory]
    [InlineData(1250, 12.50)]
    [InlineData(2500, 25.00)]
    [InlineData(5000, 50.00)]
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
            DefaultQuotaSemestral = 1250,
            DefaultQuotaAnual = 2500,
            DefaultQuotaBianual = 5000
        };

        // Act - Cast an invalid integer to TipoQuota enum (simulating corruption or future enum value)
        var invalidQuotaType = (TipoQuota)999;
        var amount = settings.GetDefaultQuotaAmount(invalidQuotaType);

        // Assert
        Assert.Equal(0, amount);
    }
}
