# CRMLight - Copilot Instructions

## Project Overview
CRMLight is a small-scale CRM system built with .NET MAUI Blazor for managing members (Sócios), clients (Clientes), events (Eventos), and financial balance (Balanço) for a Portuguese organization. It uses Entity Framework Core with SQLite for data persistence.

## Architecture
- **CRMLight.Core**: Business logic, models, services, repositories, and ViewModels
- **CRMLight**: MAUI Blazor UI with Razor components using MudBlazor
- **CRMLight.Tests**: Unit and integration tests with xUnit
- **CRMLight.UI.Tests**: UI component tests

## Key Patterns & Conventions

### Data Layer
- Use **Generic Repository Pattern**: `IGenericRepository<T>` and `GenericRepository<T>`
- Models follow Portuguese naming: `Socio`, `Cliente`, `Evento`
- Money stored as **integers in cents** (e.g., 1999 = €19.99)
- Many-to-many relationships via junction tables: `EventoSocio`, `EventoCliente`
- DbContext: `AppDbContext` with explicit relationship configuration

### Service Layer
- Thin service wrappers over repositories (e.g., `SocioService`, `EventoService`)
- Dependency injection registered in `MauiProgram.cs`
- ViewModels handle UI state and call services

### UI Patterns
- **MudBlazor components** throughout the UI
- **Localization** via `IStringLocalizer<Strings>` with `.resx` files
- Portuguese as primary language, English fallback
- Form validation with `MudForm` and data annotations
- Money input as decimal in UI, converted to cents for storage

### Testing Strategy
- **In-memory SQLite** for tests via `TestDbContextFactory`
- Integration tests verify complete workflows across layers
- Test naming: `MethodName_Scenario_ExpectedResult`
- Always dispose SQLite connections in tests

## Development Workflows

### Running the Application
```bash
# Build and run main app
dotnet run --project CRMLight/CRMLight.csproj

# Run all tests
dotnet test

# Run specific test project
dotnet test CRMLight.Tests/
```

### Database Management
- Database auto-created on first run via `Database.EnsureCreated()`
- Schema defined in `schema.sql` for reference
- Location: `%LocalAppData%/CRMLight/CRMLight.db`
- No migrations - using EnsureCreated for simplicity

### Adding New Features
1. Create model in `CRMLight.Core/Models/`
2. Add service in `CRMLight.Core/Services/`
3. Add ViewModel in `CRMLight.Core/ViewModels/`
4. Create Razor component in `CRMLight/Components/Pages/`
5. Register services in `MauiProgram.cs`
6. Add localization strings to `Strings.resx`

### Money Handling Convention
Always use integers for money storage (cents) but display as decimal euros:
```csharp
// Storage: cents as int
socio.ValorQuotas = (int)(valorEuros * 100);

// Display: euros as decimal
decimal euros = socio.ValorQuotas.Value / 100.0M;
```

### Testing New Components
- Use `TestDbContextFactory.CreateInMemorySqliteDb()` for database tests
- Always dispose the connection: `await using var _ = conn;`
- Test complete workflows in integration tests
- Mock external dependencies only when necessary

## Critical Integration Points
- **Entity Framework relationships**: Many-to-many via explicit junction entities
- **Localization**: All UI text through `IStringLocalizer` with fallbacks
- **MudBlazor validation**: Combine with data annotations for form validation
- **Service registration**: All dependencies registered in `MauiProgram.cs`

## Portuguese-Specific Context
- Date format: dd/MM/yyyy
- Currency: Euro (€) with Portuguese culture
- Field names match Portuguese business requirements (see `requirements.md`)
- Quota types: `Semestral`, `Anual`
