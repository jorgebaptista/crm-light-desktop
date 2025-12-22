using System.Globalization;
using System.Linq.Expressions;
using Bunit;
using CRMLight.Components.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using MudBlazor;
using MudBlazor.Services;

namespace CRMLight.UI.Tests.Components.Shared;

public class CrudPageTests : BunitContext, IAsyncLifetime
{
    public CrudPageTests()
    {
        Services.AddMudServices();
        Services.AddSingleton<IStringLocalizer<CRMLight.Resources.Strings>>(new TestStringLocalizer<CRMLight.Resources.Strings>());
        JSInterop.Mode = JSRuntimeMode.Loose; // Allow MudBlazor JS interop without explicit setup.
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new Task DisposeAsync() => base.DisposeAsync().AsTask();

    [Fact]
    public void CrudPage_CancelEdit_DoesNotMutateItem()
    {
        var component = Render<CrudPageHost>();

        var editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        editButton.Find("button").Click();

        var nameField = component.FindComponents<MudTextField<string>>()
            .First(field => field.Instance.Label == "Name");
        nameField.Find("input").Change("Changed");

        var cancelButton = component.FindAll("button")
            .First(button => button.TextContent.Trim() == "Cancel");
        cancelButton.Click();

        Assert.Equal("Original", component.Instance.Items[0].Name);
    }

    [Fact]
    public void CrudPage_OpenEdit_WithValidData_EnablesSave()
    {
        var component = Render<CrudPageHost>();

        var editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        editButton.Find("button").Click();

        component.WaitForAssertion(() =>
        {
            var updateButton = component.FindAll("button")
                .First(button => button.TextContent.Trim() == "Update");
            Assert.False(updateButton.HasAttribute("disabled"));
        });
    }

    private sealed class CrudPageHost : ComponentBase
    {
        public List<TestEntity> Items { get; } = new()
        {
            new TestEntity { ID = 1, Name = "Original" }
        };

        private TestEntity currentEntity = new();

        private RenderFragment TableHeaders => builder =>
        {
            builder.OpenComponent<MudTh>(0);
            builder.AddContent(1, "Name");
            builder.CloseComponent();
        };

        private RenderFragment<TestEntity> TableRow => item => builder =>
        {
            builder.OpenComponent<MudTd>(0);
            builder.AddContent(1, item.Name);
            builder.CloseComponent();
        };

        private RenderFragment FormContent => builder =>
        {
            builder.OpenComponent<MudTextField<string>>(0);
            builder.AddAttribute(1, "Label", "Name");
            builder.AddAttribute(2, "Required", true);
            builder.AddAttribute(3, "Immediate", true);
            builder.AddAttribute(4, "Value", currentEntity.Name);
            builder.AddAttribute(5, "ValueChanged", EventCallback.Factory.Create<string>(this, value => currentEntity.Name = value));
            builder.AddAttribute(6, "For", (Expression<Func<string>>)(() => currentEntity.Name));
            builder.CloseComponent();
        };

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<MudDialogProvider>(1);
            builder.CloseComponent();
            builder.OpenComponent<MudSnackbarProvider>(2);
            builder.CloseComponent();

            builder.OpenComponent<CrudPage<TestEntity>>(3);
            builder.AddAttribute(4, "Items", Items);
            builder.AddAttribute(5, "OnLoad", (Func<List<TestEntity>, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(6, "OnAdd", (Func<TestEntity, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(7, "OnUpdate", (Func<TestEntity, Task<(TestEntity entity, bool wasUpdated)>>)(entity => Task.FromResult((entity, true))));
            builder.AddAttribute(8, "OnDelete", (Func<int, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(9, "GetId", (Func<TestEntity, int>)(item => item.ID));
            builder.AddAttribute(10, "GetDisplayName", (Func<TestEntity, string>)(item => item.Name));
            builder.AddAttribute(11, "GetSearchableFields", (Func<TestEntity, IEnumerable<string>>)(item => new[] { item.Name }));
            builder.AddAttribute(12, "TableHeaders", TableHeaders);
            builder.AddAttribute(13, "TableRow", TableRow);
            builder.AddAttribute(14, "FormContent", FormContent);
            builder.AddAttribute(15, "Title", "Title");
            builder.AddAttribute(16, "Subtitle", "Subtitle");
            builder.AddAttribute(17, "AddButtonText", "Add");
            builder.AddAttribute(18, "AddTitle", "Add");
            builder.AddAttribute(19, "EditTitle", "Edit");
            builder.AddAttribute(20, "SearchLabel", "Search");
            builder.AddAttribute(21, "SearchPlaceholder", "Search");
            builder.AddAttribute(22, "CountFormat", "{0} of {1}");
            builder.AddAttribute(23, "AddIcon", Icons.Material.Filled.Add);
            builder.AddAttribute(24, "AddSuccessMessage", "Added");
            builder.AddAttribute(25, "UpdateSuccessMessage", "Updated");
            builder.AddAttribute(26, "DeleteSuccessMessage", "Deleted");
            builder.AddAttribute(27, "CurrentEntity", currentEntity);
            builder.AddAttribute(28, "CurrentEntityChanged", EventCallback.Factory.Create<TestEntity>(this, entity => currentEntity = entity));
            builder.CloseComponent();
        }
    }

    private sealed class TestEntity
    {
        public int ID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class TestStringLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, true);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(CultureInfo.InvariantCulture, name, arguments), true);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
            => Array.Empty<LocalizedString>();

        public IStringLocalizer WithCulture(CultureInfo culture) => this;
    }
}
