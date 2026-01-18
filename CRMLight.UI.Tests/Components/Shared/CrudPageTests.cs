using Bunit;
using CRMLight.Components.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using MudBlazor;
using MudBlazor.Services;
using System.Globalization;
using System.Linq.Expressions;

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
    public async Task CrudPage_CancelEdit_DoesNotMutateItem()
    {
        var component = Render<CrudPageHost>();

        var editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        await component.InvokeAsync(() => editButton.Find("button").Click());

        var nameField = component.FindComponents<MudTextField<string>>()
            .First(field => field.Instance.Label == "Name");
        await component.InvokeAsync(() => nameField.Instance.ValueChanged.InvokeAsync("Changed"));
        component.Render();

        var cancelButton = component.FindAll("button")
            .First(button => button.TextContent.Trim() == "Cancel");
        cancelButton.Click();

        Assert.Equal("Original", component.Instance.Items[0].Name);
    }

    [Fact]
    public async Task CrudPage_OpenEdit_EnablesSaveAfterChange()
    {
        var component = Render<CrudPageHost>();

        var editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        editButton.Find("button").Click();

        var updateButton = component.FindAll("button")
            .First(button => button.TextContent.Trim() == "Update");
        Assert.True(updateButton.HasAttribute("disabled"));

        var nameField = component.FindComponents<MudTextField<string>>()
            .First(field => field.Instance.Label == "Name");
        await component.InvokeAsync(() => nameField.Instance.ValueChanged.InvokeAsync("Changed"));
        component.Render();

        component.WaitForAssertion(() =>
        {
            updateButton = component.FindAll("button")
                .First(button => button.TextContent.Trim() == "Update");
            Assert.False(updateButton.HasAttribute("disabled"));
        });
    }

    [Fact]
    public async Task CrudPage_OpenEdit_ResetsDirtyStateBetweenEdits()
    {
        var component = Render<CrudPageHost>();

        var editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        editButton.Find("button").Click();

        var nameField = component.FindComponents<MudTextField<string>>()
            .First(field => field.Instance.Label == "Name");
        await component.InvokeAsync(() => nameField.Instance.ValueChanged.InvokeAsync("Changed"));
        component.Render();

        component.WaitForAssertion(() =>
        {
            var updateButton = component.FindAll("button")
                .First(button => button.TextContent.Trim() == "Update");
            Assert.False(updateButton.HasAttribute("disabled"));
        });

        var cancelButton = component.FindAll("button")
            .First(button => button.TextContent.Trim() == "Cancel");
        await component.InvokeAsync(() => cancelButton.Click());

        component.WaitForAssertion(() =>
        {
            Assert.DoesNotContain(
                component.FindAll("button"),
                button => button.TextContent.Trim() == "Update");
        }, TimeSpan.FromSeconds(5));

        editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        await component.InvokeAsync(() => editButton.Find("button").Click());

        component.WaitForAssertion(() =>
        {
            var updateButtonAfterReopen = component.FindAll("button")
                .FirstOrDefault(button => button.TextContent.Trim() == "Update");
            Assert.NotNull(updateButtonAfterReopen);
            Assert.True(updateButtonAfterReopen!.HasAttribute("disabled"));
        }, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task CrudPage_OpenEdit_WithAutocompleteAndDate_EnablesSaveAfterChange()
    {
        var component = Render<EventoCrudPageHost>();

        var editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        editButton.Find("button").Click();

        var updateButton = component.FindAll("button")
            .First(button => button.TextContent.Trim() == "Update");
        Assert.True(updateButton.HasAttribute("disabled"));

        var nameField = component.FindComponents<MudTextField<string>>()
            .First(field => field.Instance.Label == "Name");
        await component.InvokeAsync(() => nameField.Instance.ValueChanged.InvokeAsync("Changed"));
        component.Render();

        component.WaitForAssertion(() =>
        {
            updateButton = component.FindAll("button")
                .First(button => button.TextContent.Trim() == "Update");
            Assert.False(updateButton.HasAttribute("disabled"));
        });
    }

    [Fact]
    public void CrudPage_OpenEdit_WithProxyField_EnablesSaveAfterChange()
    {
        var component = Render<ProxyFieldCrudPageHost>();

        var editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        editButton.Find("button").Click();

        var updateButton = component.FindAll("button")
            .First(button => button.TextContent.Trim() == "Update");
        Assert.True(updateButton.HasAttribute("disabled"));

        var proxyField = component.FindComponents<MudNumericField<decimal?>>()
            .First(field => field.Instance.Label == "ProxyValue");
        proxyField.Find("input").Change("23.45");
        component.Render();

        component.WaitForAssertion(() =>
        {
            updateButton = component.FindAll("button")
                .First(button => button.TextContent.Trim() == "Update");
            Assert.False(updateButton.HasAttribute("disabled"));
        });
    }

    [Fact]
    public void CrudPage_OpenEdit_PopulatesPriceFields()
    {
        var component = Render<EquipmentCrudPageHost>();

        var editButton = component.FindComponents<MudIconButton>()
            .First(button => button.Instance.Icon == Icons.Material.Filled.Edit);
        editButton.Find("button").Click();

        component.WaitForAssertion(() =>
        {
            var priceFields = component.FindComponents<MudNumericField<decimal?>>()
                .Where(field => field.Instance.Label is "MemberPrice" or "ClientPrice")
                .ToList();

            var memberPriceField = priceFields.First(field => field.Instance.Label == "MemberPrice");
            var clientPriceField = priceFields.First(field => field.Instance.Label == "ClientPrice");

            Assert.Equal(12.34m, memberPriceField.Instance.Value);
            Assert.Equal(56.78m, clientPriceField.Instance.Value);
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

    private sealed class ProxyFieldCrudPageHost : ComponentBase
    {
        private List<TestEntity> Items { get; } = new()
        {
            new TestEntity { ID = 1, Name = "Original" }
        };

        private TestEntity currentEntity = new();
        private decimal? proxyValue;

        private Task OnCurrentEntityChanged(TestEntity entity)
        {
            currentEntity = entity;
            proxyValue = 12.34m;
            return Task.CompletedTask;
        }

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
            builder.AddAttribute(2, "Value", currentEntity.Name);
            builder.AddAttribute(3, "ValueChanged", EventCallback.Factory.Create<string>(this, value => currentEntity.Name = value));
            builder.CloseComponent();

            builder.OpenComponent<MudNumericField<decimal?>>(10);
            builder.AddAttribute(11, "Label", "ProxyValue");
            builder.AddAttribute(12, "Value", proxyValue);
            builder.AddAttribute(13, "ValueChanged", EventCallback.Factory.Create<decimal?>(this, value => proxyValue = value));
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
            builder.AddAttribute(28, "CurrentEntityChanged", EventCallback.Factory.Create<TestEntity>(this, OnCurrentEntityChanged));
            builder.CloseComponent();
        }
    }

    private sealed class EventoCrudPageHost : ComponentBase
    {
        private List<EventoEntity> Items { get; } = new()
        {
            new EventoEntity
            {
                ID = 1,
                NomeEvento = "Evento",
                TipoEvento = "Quota",
                DataEvento = new DateTime(2024, 10, 12)
            }
        };

        private EventoEntity currentEntity = new();
        private DateTime? eventoDate;

        private Task OnCurrentEntityChanged(EventoEntity entity)
        {
            currentEntity = entity;
            eventoDate = currentEntity.DataEvento;
            return Task.CompletedTask;
        }

        private Task<IEnumerable<string>> SearchTipos(string value, System.Threading.CancellationToken _)
        {
            var items = new List<string> { "Quota", "Treino" };
            if (!string.IsNullOrWhiteSpace(value))
            {
                items = items
                    .Where(item => item.Contains(value, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return Task.FromResult<IEnumerable<string>>(items);
        }

        private RenderFragment TableHeaders => builder =>
        {
            builder.OpenComponent<MudTh>(0);
            builder.AddContent(1, "Name");
            builder.CloseComponent();
        };

        private RenderFragment<EventoEntity> TableRow => item => builder =>
        {
            builder.OpenComponent<MudTd>(0);
            builder.AddContent(1, item.NomeEvento);
            builder.CloseComponent();
        };

        private RenderFragment FormContent => builder =>
        {
            builder.OpenComponent<MudTextField<string>>(0);
            builder.AddAttribute(1, "Label", "Name");
            builder.AddAttribute(2, "Required", true);
            builder.AddAttribute(3, "Immediate", true);
            builder.AddAttribute(4, "Value", currentEntity.NomeEvento);
            builder.AddAttribute(5, "ValueChanged", EventCallback.Factory.Create<string>(this, value => currentEntity.NomeEvento = value));
            builder.AddAttribute(6, "For", (Expression<Func<string>>)(() => currentEntity.NomeEvento));
            builder.CloseComponent();

            builder.OpenComponent<MudAutocomplete<string>>(10);
            builder.AddAttribute(11, "Label", "Type");
            builder.AddAttribute(12, "Required", true);
            builder.AddAttribute(13, "Immediate", true);
            builder.AddAttribute(14, "Strict", false);
            builder.AddAttribute(15, "CoerceText", true);
            builder.AddAttribute(16, "ResetValueOnEmptyText", false);
            builder.AddAttribute(17, "Value", currentEntity.TipoEvento);
            builder.AddAttribute(18, "ValueChanged", EventCallback.Factory.Create<string>(this, value => currentEntity.TipoEvento = value));
            builder.AddAttribute(19, "For", (Expression<Func<string>>)(() => currentEntity.TipoEvento));
            builder.AddAttribute(20, "SearchFunc", (Func<string, System.Threading.CancellationToken, Task<IEnumerable<string>>>)SearchTipos);
            builder.CloseComponent();

            builder.OpenComponent<MudDatePicker>(30);
            builder.AddAttribute(31, "Label", "Date");
            builder.AddAttribute(32, "Required", true);
            builder.AddAttribute(33, "Date", eventoDate);
            builder.AddAttribute(34, "DateChanged", EventCallback.Factory.Create<DateTime?>(this, value =>
            {
                eventoDate = value;
                if (value.HasValue)
                {
                    currentEntity.DataEvento = value.Value;
                }
            }));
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

            builder.OpenComponent<CrudPage<EventoEntity>>(3);
            builder.AddAttribute(4, "Items", Items);
            builder.AddAttribute(5, "OnLoad", (Func<List<EventoEntity>, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(6, "OnAdd", (Func<EventoEntity, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(7, "OnUpdate", (Func<EventoEntity, Task<(EventoEntity entity, bool wasUpdated)>>)(entity => Task.FromResult((entity, true))));
            builder.AddAttribute(8, "OnDelete", (Func<int, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(9, "GetId", (Func<EventoEntity, int>)(item => item.ID));
            builder.AddAttribute(10, "GetDisplayName", (Func<EventoEntity, string>)(item => item.NomeEvento));
            builder.AddAttribute(11, "GetSearchableFields", (Func<EventoEntity, IEnumerable<string>>)(item => new[] { item.NomeEvento, item.TipoEvento }));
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
            builder.AddAttribute(28, "CurrentEntityChanged", EventCallback.Factory.Create<EventoEntity>(this, OnCurrentEntityChanged));
            builder.CloseComponent();
        }

        private sealed class EventoEntity
        {
            public int ID { get; set; }
            public string NomeEvento { get; set; } = string.Empty;
            public string TipoEvento { get; set; } = string.Empty;
            public DateTime DataEvento { get; set; }
        }
    }

    private sealed class EquipmentCrudPageHost : ComponentBase
    {
        private List<EquipmentEntity> Items { get; } = new()
        {
            new EquipmentEntity
            {
                ID = 1,
                Name = "Item",
                PriceSocioCents = 1234,
                PriceClienteCents = 5678
            }
        };

        private EquipmentEntity currentItem = new();
        private decimal? priceSocioEuro;
        private decimal? priceClienteEuro;

        private Task OnCurrentItemChanged(EquipmentEntity item)
        {
            currentItem = item;
            priceSocioEuro = currentItem.PriceSocioCents > 0 ? currentItem.PriceSocioCents / 100.0M : null;
            priceClienteEuro = currentItem.PriceClienteCents > 0 ? currentItem.PriceClienteCents / 100.0M : null;
            return Task.CompletedTask;
        }

        private RenderFragment TableHeaders => builder =>
        {
            builder.OpenComponent<MudTh>(0);
            builder.AddContent(1, "Name");
            builder.CloseComponent();
        };

        private RenderFragment<EquipmentEntity> TableRow => item => builder =>
        {
            builder.OpenComponent<MudTd>(0);
            builder.AddContent(1, item.Name);
            builder.CloseComponent();
        };

        private RenderFragment FormContent => builder =>
        {
            builder.OpenComponent<MudNumericField<decimal?>>(0);
            builder.AddAttribute(1, "Label", "MemberPrice");
            builder.AddAttribute(2, "Value", priceSocioEuro);
            builder.AddAttribute(3, "ValueChanged", EventCallback.Factory.Create<decimal?>(this, value => priceSocioEuro = value));
            builder.CloseComponent();

            builder.OpenComponent<MudNumericField<decimal?>>(10);
            builder.AddAttribute(11, "Label", "ClientPrice");
            builder.AddAttribute(12, "Value", priceClienteEuro);
            builder.AddAttribute(13, "ValueChanged", EventCallback.Factory.Create<decimal?>(this, value => priceClienteEuro = value));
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

            builder.OpenComponent<CrudPage<EquipmentEntity>>(3);
            builder.AddAttribute(4, "Items", Items);
            builder.AddAttribute(5, "OnLoad", (Func<List<EquipmentEntity>, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(6, "OnAdd", (Func<EquipmentEntity, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(7, "OnUpdate", (Func<EquipmentEntity, Task<(EquipmentEntity entity, bool wasUpdated)>>)(entity => Task.FromResult((entity, true))));
            builder.AddAttribute(8, "OnDelete", (Func<int, Task>)(_ => Task.CompletedTask));
            builder.AddAttribute(9, "GetId", (Func<EquipmentEntity, int>)(item => item.ID));
            builder.AddAttribute(10, "GetDisplayName", (Func<EquipmentEntity, string>)(item => item.Name));
            builder.AddAttribute(11, "GetSearchableFields", (Func<EquipmentEntity, IEnumerable<string>>)(item => new[] { item.Name }));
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
            builder.AddAttribute(27, "CurrentEntity", currentItem);
            builder.AddAttribute(28, "CurrentEntityChanged", EventCallback.Factory.Create<EquipmentEntity>(this, OnCurrentItemChanged));
            builder.CloseComponent();
        }

        private sealed class EquipmentEntity
        {
            public int ID { get; set; }
            public string Name { get; set; } = string.Empty;
            public int PriceSocioCents { get; set; }
            public int PriceClienteCents { get; set; }
        }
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
