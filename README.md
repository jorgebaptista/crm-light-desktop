# CRMLight

[![.NET MAUI CI](https://github.com/jorgebaptista/crm-light/actions/workflows/main.yml/badge.svg)](https://github.com/jorgebaptista/crm-light/actions/workflows/main.yml)
[![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-12.0-239120?logo=csharp)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![Blazor](https://img.shields.io/badge/Blazor-9.0-512BD4?logo=blazor)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![MudBlazor](https://img.shields.io/badge/MudBlazor-8.3.0-594AE2?logo=data:image/svg+xml;base64,PHN2ZyB3aWR0aD0iMjQiIGhlaWdodD0iMjQiIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0ibm9uZSIgeG1sbnM9Imh0dHA6Ly93d3cudzMub3JnLzIwMDAvc3ZnIj4KPHBhdGggZD0iTTEyIDJMMTMuMDkgOC4yNkwyMCA5TDEzLjA5IDE1Ljc0TDEyIDIyTDEwLjkxIDE1Ljc0TDQgOUwxMC45MSA4LjI2TDEyIDJaIiBmaWxsPSJ3aGl0ZSIvPgo8L3N2Zz4K)](https://mudblazor.com/)

A professional customer relationship management system built for companies, clubs, and community organizations.

## Overview

CRMLight is a modern .NET MAUI Blazor application designed to streamline member management, event organization, and financial tracking for running clubs and similar organizations.

## Example Features

- **Member Management** - Track member information, quotas, and payment status
- **Client Management** - Manage non-member clients and their participation
- **Event Organization** - Create and manage events with participant tracking
- **Financial Overview** - Monitor club finances, quotas, and expenses
- **Dashboard Analytics** - Real-time insights into club activities and growth

## Technology Stack

- **.NET 9** with MAUI Blazor for cross-platform desktop applications
- **Entity Framework Core** with SQLite for data persistence
- **MudBlazor** for responsive UI components
- **xUnit** for testing

## Getting Started

1. **Prerequisites**: .NET 9 SDK or later
2. **Clone the repository**
3. **Run the application**: `dotnet run --project CRMLight/CRMLight.csproj`
4. **Run tests**: `dotnet test`

The application will automatically create the SQLite database on first run.

## Localization

- Uses `.resx` resources with `IStringLocalizer<CRMLight.Resources.Strings>`.
- Default language: English (`Resources/Strings.resx`). Portuguese (Portugal) in `Resources/Strings.pt-PT.resx`.
- All UI strings in Razor views (pages, layout, dialogs) now use `L["Key"]`.
- To add or change text:
  - Add the key/value to both `CRMLight/Resources/Strings.resx` and `CRMLight/Resources/Strings.pt-PT.resx`.
  - Reference it in Razor with `@L["YourKey"]`.
- Window title is localized via `AppWindowTitle` using `ResourceManager`.
- The static loader in `wwwroot/index.html` shows a neutral English message; Blazor UI is fully localized after load.

## Architecture

- **CRMLight.Core** - Business logic, models, and services
- **CRMLight** - MAUI Blazor UI application
- **CRMLight.Tests** - Unit and integration tests
- **CRMLight.UI.Tests** - UI component tests

Built with clean architecture principles, dependency injection, and comprehensive test coverage.
