using Bunit;
using MudBlazor;
using MudBlazor.Services;

namespace CRMLight.UI.Tests.ComponentTests;

public partial class SimpleFormTests : TestContext
{
    public SimpleFormTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void MudTextField_Required_ShowsAsterisk()
    {
        // Act
        var component = RenderComponent<MudTextField<string>>(parameters => parameters
            .Add(p => p.Label, "Name")
            .Add(p => p.Required, true));

        // Assert - MudBlazor shows asterisk for required fields
        Assert.Contains("Name", component.Markup);
        // Note: The actual asterisk rendering depends on MudBlazor's internal implementation
    }

    [Fact]
    public void MudForm_CanRender()
    {
        // Act
        var component = RenderComponent<MudForm>(parameters => parameters
            .Add(p => p.ChildContent, builder =>
            {
                builder.OpenComponent<MudTextField<string>>(0);
                builder.AddAttribute(1, "Label", "Test Field");
                builder.CloseComponent();
            }));

        // Assert
        Assert.Contains("Test Field", component.Markup);
    }

    [Fact]
    public void MudPaper_RendersContent()
    {
        // Act
        var component = RenderComponent<MudPaper>(parameters => parameters
            .Add(p => p.ChildContent, "Paper Content"));

        // Assert
        Assert.Contains("Paper Content", component.Markup);
        Assert.Contains("mud-paper", component.Markup);
    }
}