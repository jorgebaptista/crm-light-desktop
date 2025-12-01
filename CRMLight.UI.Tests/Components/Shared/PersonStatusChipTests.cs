using Bunit;
using CRMLight.Components.Shared;
using CRMLight.Core.Models;
using Microsoft.Extensions.Localization;
using MudBlazor.Services;

namespace CRMLight.UI.Tests.Components.Shared;

/// <summary>
/// Tests for PersonStatusChip component.
/// </summary>
public class PersonStatusChipTests : BunitContext, IAsyncLifetime
{
    public PersonStatusChipTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose; // Allow all JS interop calls without explicit setup

        // Mock the localizer to return the key as the value
        var mockLocalizer = new MockStringLocalizer<CRMLight.Resources.Strings>();
        Services.AddSingleton<IStringLocalizer<CRMLight.Resources.Strings>>(mockLocalizer);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new Task DisposeAsync() => base.DisposeAsync().AsTask();

    [Fact]
    public void PersonStatusChip_DisplaysSocio_WithSuccessColor()
    {
        // Arrange & Act
        var component = Render<PersonStatusChip>(parameters => parameters
            .Add(p => p.Status, PersonStatus.Socio));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);

        // Check for success color class
        Assert.Contains("mud-chip-color-success", chip.ClassName);

        // Check text content
        Assert.Contains("Socio", component.Markup);
    }

    [Fact]
    public void PersonStatusChip_DisplaysCliente_WithInfoColor()
    {
        // Arrange & Act
        var component = Render<PersonStatusChip>(parameters => parameters
            .Add(p => p.Status, PersonStatus.Cliente));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);

        // Check for info color class
        Assert.Contains("mud-chip-color-info", chip.ClassName);

        // Check text content
        Assert.Contains("Cliente", component.Markup);
    }

    [Fact]
    public void PersonStatusChip_DisplaysInactive_WithDefaultColor()
    {
        // Arrange & Act
        var component = Render<PersonStatusChip>(parameters => parameters
            .Add(p => p.Status, PersonStatus.Inactive));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);

        // Check for default color class
        Assert.Contains("mud-chip-color-default", chip.ClassName);

        // Check text content
        Assert.Contains("Inactive", component.Markup);
    }

    [Fact]
    public void PersonStatusChip_RespectsSizeParameter()
    {
        // Arrange & Act
        var component = Render<PersonStatusChip>(parameters => parameters
            .Add(p => p.Status, PersonStatus.Socio)
            .Add(p => p.Size, MudBlazor.Size.Medium));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);

        // Check for medium size class
        Assert.Contains("mud-chip-size-medium", chip.ClassName);
    }

    [Fact]
    public void PersonStatusChip_DefaultsToSmallSize()
    {
        // Arrange & Act
        var component = Render<PersonStatusChip>(parameters => parameters
            .Add(p => p.Status, PersonStatus.Socio));

        // Assert
        var chip = component.Find(".mud-chip");
        Assert.NotNull(chip);

        // Check for small size class (default)
        Assert.Contains("mud-chip-size-small", chip.ClassName);
    }

    [Fact]
    public void PersonStatusChip_IncludesIcon()
    {
        // Arrange & Act
        var component = Render<PersonStatusChip>(parameters => parameters
            .Add(p => p.Status, PersonStatus.Socio));

        // Assert
        var icon = component.Find(".mud-icon-root");
        Assert.NotNull(icon);
    }
}

/// <summary>
/// Mock string localizer that returns the key as the value.
/// </summary>
public class MockStringLocalizer<T> : IStringLocalizer<T>
{
    public LocalizedString this[string name] => new(name, name, false);

    public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments), false);

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
    {
        throw new NotImplementedException();
    }
}