using Bunit;
using CRMLight.Components.Shared;
using MudBlazor.Services;

namespace CRMLight.UI.Tests.Components.Shared;

/// <summary>
/// Tests for QuotaDueDateChip component.
/// </summary>
public class QuotaDueDateChipTests : BunitContext, IAsyncLifetime
{
    public QuotaDueDateChipTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose; // Allow all JS interop calls without explicit setup
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new Task DisposeAsync() => base.DisposeAsync().AsTask();

    [Fact]
    public void QuotaDueDateChip_ShowsErrorColor_WhenOverdue()
    {
        // Arrange
        var overdueDate = DateTime.Today.AddDays(-10);

        // Act
        var component = Render<QuotaDueDateChip>(parameters => parameters
            .Add(p => p.DueDate, overdueDate));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);
        Assert.Contains("mud-chip-color-error", chip.ClassName);
        Assert.Contains(overdueDate.ToString("dd/MM/yyyy"), component.Markup);
    }

    [Fact]
    public void QuotaDueDateChip_ShowsWarningColor_WhenDueWithin30Days()
    {
        // Arrange
        var soonDate = DateTime.Today.AddDays(15);

        // Act
        var component = Render<QuotaDueDateChip>(parameters => parameters
            .Add(p => p.DueDate, soonDate));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);
        Assert.Contains("mud-chip-color-warning", chip.ClassName);
        Assert.Contains(soonDate.ToString("dd/MM/yyyy"), component.Markup);
    }

    [Fact]
    public void QuotaDueDateChip_ShowsDefaultColor_WhenDueInFuture()
    {
        // Arrange
        var futureDate = DateTime.Today.AddDays(60);

        // Act
        var component = Render<QuotaDueDateChip>(parameters => parameters
            .Add(p => p.DueDate, futureDate));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);
        Assert.Contains("mud-chip-color-default", chip.ClassName);
        Assert.Contains(futureDate.ToString("dd/MM/yyyy"), component.Markup);
    }

    [Fact]
    public void QuotaDueDateChip_ShowsDash_WhenNullDate()
    {
        // Arrange & Act
        var component = Render<QuotaDueDateChip>(parameters => parameters
            .Add(p => p.DueDate, (DateTime?)null));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);
        Assert.Contains("mud-chip-color-default", chip.ClassName);
        Assert.Contains("-", component.Markup);
    }

    [Fact]
    public void QuotaDueDateChip_ShowsWarningColor_OnExactly30DaysFromNow()
    {
        // Arrange
        var exactlyThirtyDays = DateTime.Today.AddDays(30);

        // Act
        var component = Render<QuotaDueDateChip>(parameters => parameters
            .Add(p => p.DueDate, exactlyThirtyDays));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);
        Assert.Contains("mud-chip-color-warning", chip.ClassName);
    }

    [Fact]
    public void QuotaDueDateChip_ShowsDefaultColor_OnExactly31DaysFromNow()
    {
        // Arrange
        var thirtyOneDays = DateTime.Today.AddDays(31);

        // Act
        var component = Render<QuotaDueDateChip>(parameters => parameters
            .Add(p => p.DueDate, thirtyOneDays));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);
        Assert.Contains("mud-chip-color-default", chip.ClassName);
    }

    [Fact]
    public void QuotaDueDateChip_ShowsErrorColor_OnToday_IfDueToday()
    {
        // Arrange
        var today = DateTime.Today;

        // Act - Due date is today (technically not overdue but let's check behavior)
        var component = Render<QuotaDueDateChip>(parameters => parameters
            .Add(p => p.DueDate, today));

        // Assert - Today should show warning (0 days <= 30)
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);
        Assert.Contains("mud-chip-color-warning", chip.ClassName);
    }
}