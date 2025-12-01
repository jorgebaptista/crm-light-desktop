using Bunit;
using CRMLight.Components.Shared;
using MudBlazor.Services;

namespace CRMLight.UI.Tests.Components.Shared;

/// <summary>
/// Tests for BirthdayIndicator component.
/// </summary>
public class BirthdayIndicatorTests : BunitContext, IAsyncLifetime
{
    public BirthdayIndicatorTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose; // Allow all JS interop calls without explicit setup
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new Task DisposeAsync() => base.DisposeAsync().AsTask();

    [Fact]
    public void BirthdayIndicator_ShowsCakeIcon_WhenBirthdayIsToday()
    {
        // Arrange
        var today = DateTime.Today;
        var birthDate = today.AddYears(-30); // 30 years ago today

        // Act
        var component = Render<BirthdayIndicator>(parameters => parameters
            .Add(p => p.BirthDate, birthDate));

        // Assert
        var icon = component.Find(".mud-icon-root");
        Assert.NotNull(icon);

        // MudBlazor uses SVG icons, check that an icon was rendered
        Assert.Contains("mud-icon-root", component.Markup);
    }

    [Fact]
    public void BirthdayIndicator_ShowsNothing_WhenBirthdayIsNotToday()
    {
        // Arrange
        var tomorrow = DateTime.Today.AddDays(1);
        var birthDate = tomorrow.AddYears(-30);

        // Act
        var component = Render<BirthdayIndicator>(parameters => parameters
            .Add(p => p.BirthDate, birthDate));

        // Assert
        // Should render empty (no icon)
        Assert.DoesNotContain("mud-icon-root", component.Markup);
    }

    [Fact]
    public void BirthdayIndicator_ShowsNothing_WhenBirthDateIsNull()
    {
        // Arrange & Act
        var component = Render<BirthdayIndicator>(parameters => parameters
            .Add(p => p.BirthDate, (DateTime?)null));

        // Assert
        Assert.DoesNotContain("mud-icon-root", component.Markup);
    }

    [Fact]
    public void BirthdayIndicator_AppliesCustomCssClass()
    {
        // Arrange
        var today = DateTime.Today;
        var birthDate = today.AddYears(-25);

        // Act
        var component = Render<BirthdayIndicator>(parameters => parameters
            .Add(p => p.BirthDate, birthDate)
            .Add(p => p.Class, "custom-class"));

        // Assert
        Assert.Contains("custom-class", component.Markup);
    }

    [Fact]
    public void BirthdayIndicator_UsesDefaultCssClass_WhenNotSpecified()
    {
        // Arrange
        var today = DateTime.Today;
        var birthDate = today.AddYears(-40);

        // Act
        var component = Render<BirthdayIndicator>(parameters => parameters
            .Add(p => p.BirthDate, birthDate));

        // Assert
        // Default class is "ms-1"
        Assert.Contains("ms-1", component.Markup);
    }

    [Fact]
    public void BirthdayIndicator_MatchesBirthday_RegardlessOfYear()
    {
        // Arrange
        var today = DateTime.Today;

        // Test with different birth years but same day/month
        var birthDate1 = new DateTime(1990, today.Month, today.Day);
        var birthDate2 = new DateTime(2000, today.Month, today.Day);
        var birthDate3 = new DateTime(1950, today.Month, today.Day);

        // Act
        var component1 = Render<BirthdayIndicator>(parameters => parameters
            .Add(p => p.BirthDate, birthDate1));
        var component2 = Render<BirthdayIndicator>(parameters => parameters
            .Add(p => p.BirthDate, birthDate2));
        var component3 = Render<BirthdayIndicator>(parameters => parameters
            .Add(p => p.BirthDate, birthDate3));

        // Assert - All should show the icon
        Assert.Contains("mud-icon-root", component1.Markup);
        Assert.Contains("mud-icon-root", component2.Markup);
        Assert.Contains("mud-icon-root", component3.Markup);
    }
}