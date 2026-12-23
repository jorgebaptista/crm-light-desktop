# CRMLight Desktop

A Windows app built for Cool Runners Loulé, a running club in Portugal. It brings membership dues, event registrations, equipment sales and the club ledger together in one local SQLite database. The interface is available in Portuguese and English.

**Archived portfolio project.** This edition preserves the development history with private material removed. The screenshots show the running app with fictional people and transactions.

![Portuguese dashboard with membership, upcoming events and the club balance](docs/dashboard.png)

## Did the workshop cover its costs?

Open **Balanço → Eventos agregados** to group payments and expenses by event. In this example, the sports nutrition workshop brought in €90 and cost €215. Expand the row to inspect the 11 transactions behind the €125 loss. Switch to individual transactions to review the ledger or export it to CSV.

![Financial view with the eight-person workshop and its income, costs and loss](docs/finances.png)

## Run the local demo

On x64 Windows, use PowerShell with a .NET SDK, the .NET 9 runtime, the MAUI Windows workload and WebView2. The app targets .NET 9. The demo needs no account or Google credentials.

```powershell
git clone https://github.com/jorgebaptista/crm-light-desktop.git
Set-Location crm-light-desktop
dotnet workload install maui-windows
dotnet build .\CRMLight\CRMLight.sln -c Debug
dotnet test .\CRMLight\CRMLight.sln -c Debug --no-build

$env:CRMLIGHT_DEMO = '1'
try {
    & .\CRMLight\bin\Debug\net9.0-windows10.0.19041.0\win-x64\CRMLight.exe
} finally {
    Remove-Item Env:\CRMLIGHT_DEMO
}
```

The [demo generator](CRMLight/Services/DatabaseSeederService.cs) creates sample records on first launch. Reopen with the same flag to keep your changes. Dates are relative to the day you start, so annual totals can differ from the screenshots.

Demo data lives in `%LOCALAPPDATA%\CRMLightDemo`. Google Drive backup is disabled in this mode. Launching without the flag uses a separate database in `%LOCALAPPDATA%\CRMLightDesktop`. Use fictional data for evaluation.

## Follow a sale through the code

1. The [.NET MAUI Blazor Hybrid UI](CRMLight/Components) uses MudBlazor for forms, tables and dialogs.
2. [EquipmentService](CRMLight.Core/Services/EquipmentService.cs) links a paid sale to a ledger transaction. The core services store money in integer cents and persist records through Entity Framework Core.
3. [BalancoService](CRMLight.Core/Services/BalancoService.cs) supplies the financial view. [Integration tests](CRMLight.Tests/Integration) exercise workflows against in-memory SQLite, and [component tests](CRMLight.UI.Tests) cover the UI.

The [build workflows](.github/workflows) and [Inno Setup script](installer/CRMLight-Setup.iss) are included for reference. This archive publishes no installers.
