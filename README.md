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

### For Users

Download `CRMLight-Setup-v{version}-x64.exe` from [Releases](https://github.com/jorgebaptista/crm-light/releases) and run the installer.

See [`installer/README.md`](installer/README.md) for requirements and troubleshooting.

### For Developers

**Prerequisites**: .NET 9 SDK

```bash
git clone https://github.com/jorgebaptista/crm-light.git
cd crm-light

# Configure OAuth (for Google Drive backup feature)
cp CRMLight/Resources/Raw/oauth.defaults.json.template CRMLight/Resources/Raw/oauth.defaults.json
# Edit oauth.defaults.json with your Google Cloud OAuth credentials
# (or use .env files - see below)

dotnet run --project CRMLight/CRMLight.csproj
```

**OAuth Configuration Options:**

1. **oauth.defaults.json** (packaged with app) - Copy the template and add your credentials
2. **.env files** (development override) - Use `.env` or `.env.local` in project root

**Testing**: `dotnet test` or see [`.github/README.md`](.github/README.md) for coverage tools

## Architecture

- **CRMLight.Core** - Business logic, models, and services
- **CRMLight** - MAUI Blazor UI application
- **CRMLight.Tests** - Unit and integration tests
- **CRMLight.UI.Tests** - UI component tests

Built with clean architecture principles, dependency injection, and comprehensive test coverage.
