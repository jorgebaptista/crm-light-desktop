using Bunit;
using MudBlazor;
using MudBlazor.Services;

namespace CRMLight.UI.Tests.ComponentTests;

public partial class MudBlazorIntegrationTests : TestContext
{
    public MudBlazorIntegrationTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void MudButton_RendersCorrectly()
    {
        // Act
        var component = RenderComponent<MudButton>(parameters => parameters
            .Add(p => p.Color, MudBlazor.Color.Primary)
            .Add(p => p.Variant, Variant.Filled)
            .Add(p => p.ChildContent, "Test Button"));

        // Assert
        Assert.Contains("Test Button", component.Markup);
        Assert.Contains("mud-button", component.Markup);
    }

    [Fact]
    public void MudButton_Click_TriggersEvent()
    {
        // Arrange
        var clicked = false;

        // Act
        var component = RenderComponent<MudButton>(parameters => parameters
            .Add(p => p.OnClick, () => clicked = true)
            .Add(p => p.ChildContent, "Click Me"));

        var button = component.Find("button");
        button.Click();

        // Assert
        Assert.True(clicked);
    }

    [Fact]
    public void MudTextField_RendersWithLabel()
    {
        // Act
        var component = RenderComponent<MudTextField<string>>(parameters => parameters
            .Add(p => p.Label, "Test Label")
            .Add(p => p.Value, "Test Value"));

        // Assert
        Assert.Contains("Test Label", component.Markup);
        Assert.Contains("Test Value", component.Markup);
    }
}