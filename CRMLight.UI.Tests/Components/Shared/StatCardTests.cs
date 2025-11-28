using Bunit;
using CRMLight.Components.Shared;
using MudBlazor;
using MudBlazor.Services;

namespace CRMLight.UI.Tests.Components.Shared;

public partial class StatCardTests : BunitContext, IAsyncLifetime
{
    public StatCardTests()
    {
        Services.AddMudServices();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new Task DisposeAsync() => base.DisposeAsync().AsTask();

    [Fact]
    public void StatCard_ShowsLoadingState_WhenIsLoadingIsTrue()
    {
        // Arrange & Act
        var component = Render<StatCard>(parameters => parameters
            .Add(p => p.Icon, Icons.Material.Filled.Group)
            .Add(p => p.IconColor, MudBlazor.Color.Success)
            .Add(p => p.Label, "Test Label")
            .Add(p => p.IsLoading, true));

        // Assert
        var progressCircular = component.Find(".mud-progress-circular");
        Assert.NotNull(progressCircular);

        // Should not show the value when loading
        Assert.Throws<ElementNotFoundException>(() => component.Find(".fw-bold"));
    }

    [Fact]
    public void StatCard_ShowsValue_WhenIsLoadingIsFalse()
    {
        // Arrange & Act
        var component = Render<StatCard>(parameters => parameters
            .Add(p => p.Icon, Icons.Material.Filled.Group)
            .Add(p => p.IconColor, MudBlazor.Color.Success)
            .Add(p => p.Value, "127")
            .Add(p => p.Label, "Membros Ativos")
            .Add(p => p.IsLoading, false)
            .Add(p => p.ShowProgress, true)
            .Add(p => p.ProgressValue, 85.0));

        // Assert
        var valueText = component.Find(".fw-bold");
        Assert.Equal("127", valueText.TextContent);

        var bodyTexts = component.FindAll(".mud-typography-body2");
        var labelText = bodyTexts[0];
        Assert.Equal("Membros Ativos", labelText.TextContent);

        var progressBar = component.Find(".mud-progress-linear");
        Assert.NotNull(progressBar);
    }

    [Fact]
    public void StatCard_HidesProgress_WhenShowProgressIsFalse()
    {
        // Arrange & Act
        var component = Render<StatCard>(parameters => parameters
            .Add(p => p.Icon, Icons.Material.Filled.Euro)
            .Add(p => p.Value, "€2,450.00")
            .Add(p => p.Label, "Saldo Atual")
            .Add(p => p.IsLoading, false)
            .Add(p => p.ShowProgress, false));

        // Assert
        Assert.Throws<ElementNotFoundException>(() => component.Find(".mud-progress-linear"));
    }
}