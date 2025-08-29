# CRMLight - Copilot Instructions

Make sure to check AGENTS.md for detailed guidelines on working with this project.

## Project Overview
CRMLight is a professional small-scale CRM system built with .NET MAUI Blazor for managing members (Sócios), clients (Clientes), events (Eventos), and financial balance (Balanço) for Cool Runners Loulé, a Portuguese running club. It uses Entity Framework Core with SQLite for data persistence and features beautiful dual-brand integration.

## Architecture
- **CRMLight.Core**: Business logic, models, services, repositories, and ViewModels
- **CRMLight**: MAUI Blazor UI with Razor components using MudBlazor
- **CRMLight.Tests**: Unit and integration tests with xUnit
- **CRMLight.UI.Tests**: UI component tests

## Key Patterns & Conventions

Please make sure to use reusable components and keep it consistent everywhere. If you spot places where things are reinventing the wheel, propose a reusable solution or reuse existing components!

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
- All ViewModels implement `INotifyPropertyChanged` for data binding

### UI Patterns & Design Preferences
- **MudBlazor components** throughout the UI — do not mix other UI frameworks, make sure to use reusable components and keep consistent everywhere!!!!
- **Beautiful coral theme** (#FF6B7D) derived from Cool Runners branding
- **Clean, professional design** - avoid cluttered interfaces
- **Wide navigation buttons** in sidebar with smooth hover animations
- **Static sidebar** - should never scroll with content
- **Dual-brand integration**: CRMLight (software) + Cool Runners (club)
- **Localization** via `IStringLocalizer<Strings>` with `.resx` files (PascalCase keys; add to both en + pt-PT)
- Portuguese as primary language, English fallback
- Form validation with `MudForm` and data annotations
- Money input as decimal in UI, converted to cents for storage

### Brand Identity & Visual Guidelines
- **Primary Colors**: 
  - Cool Runners coral: #FF6B7D (primary brand color)
  - Gradient variations: #E85A6D, #C5707E
- **Dual Branding**:
  - CRMLight icon + text in header (software identity)
  - Cool Runners logo at sidebar bottom (club identity)
- **Background Preferences**:
  - Clean white/light gray for headers
  - Beautiful coral gradients for sidebars
  - Light gray (#F8FAFC) for content areas
- **Typography**: Clean, professional, avoid cramped layouts
- **Icons**: Cool Runners everywhere (Windows, browser, title bars)

### File Organization Best Practices
- **Assets Structure**:
  ```
  Resources/Images/
  ├── Branding/     (CRMLight software assets)
  ├── Logos/        (Cool Runners club assets)
  wwwroot/          (Only active UI assets)
  ```
- **Clean up unused files** immediately
- **Follow naming conventions**: lowercase with underscores for assets
- **Optimize file sizes** and remove duplicates

### Testing Strategy
- **In-memory SQLite** for tests via `TestDbContextFactory`
- Integration tests verify complete workflows across layers
- Test naming: `MethodName_Scenario_ExpectedResult`
- Always dispose SQLite connections: `var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb(); await using var _ = conn;`
- **Comprehensive coverage**: Aim for real-world scenarios
 - UI component tests in `CRMLight.UI.Tests` using bUnit + MudBlazor services
 - Resolve MudBlazor analyzer warnings (e.g., MUD0002) in changed files

## Development Workflows

### Running the Application
```bash
# Build and run the app (Windows MAUI)
dotnet build CRMLight/CRMLight.sln
dotnet run --project CRMLight/CRMLight.csproj

# Run all tests (should always pass!)
dotnet test CRMLight/CRMLight.sln

# Clean formatting
dotnet format CRMLight/CRMLight.sln
```

### Database Management
- Database auto-created on first run via `Database.EnsureCreated()` (simple approach)
- Schema defined by Code First models in EF Core
- Location: `%LocalAppData%/CRMLight/CRMLight.db`
- **No migrations** - using EnsureCreated for simplicity and rapid development
- **Pure EF Core** - no manual SQL, all through DbContext and models

### Adding New Features (User's Preferred Workflow)
1. **Plan thoroughly** - Understand requirements completely
2. **Create model** in `CRMLight.Core/Models/` with Portuguese names
3. **Add service** in `CRMLight.Core/Services/` 
4. **Add ViewModel** with proper data binding and error handling
5. **Create beautiful Razor component** with MudBlazor
6. **Register all services** in `MauiProgram.cs`
7. **Add localization strings** to `Strings.resx`
8. **Create comprehensive tests** for all layers
9. **Run full test suite** to ensure quality
10. **Clean up any redundancies** immediately

### User's Design Philosophy
- **"Less is more"** - Clean, uncluttered interfaces
- **"Professional quality"** - Enterprise-grade polish
- **"Club identity matters"** - Respect Cool Runners branding
- **"Performance first"** - Fast, responsive, optimized
- **"Real data always"** - No hardcoded demo values in production
- **"Wide navigation"** - Easy clicking, smooth animations
- **"Clean code"** - No redundancies, follow best practices

## Critical Integration Points
- **Entity Framework relationships**: Many-to-many via explicit junction entities
- **Localization**: All UI text through `IStringLocalizer` with fallbacks
- **MudBlazor validation**: Combine with data annotations for form validation
- **Service registration**: All dependencies registered in `MauiProgram.cs`
- **Brand consistency**: CRMLight + Cool Runners integration throughout
- **Asset optimization**: Clean file structure, remove unused assets

## Money Handling Convention
Always use integers for money storage (cents) but display as decimal euros:
```csharp
// Storage: cents as int
socio.ValorQuotas = (int)(valorEuros * 100);

// Display: euros as decimal  
decimal euros = socio.ValorQuotas.Value / 100.0M;
```

## Portuguese-Specific Context
- Date format: dd/MM/yyyy
- Currency: Euro (€) with Portuguese culture
- Field names match Portuguese business requirements
- Quota types: `Semestral`, `Anual`, `Bianual`
- Always prioritize Portuguese in UI text

## Design System
- **Header**: Clean white background, CRMLight icon + text, clickable to home
- **Sidebar**: Beautiful coral gradient, static positioning, wide nav buttons
- **Content**: Light gray background, MudBlazor cards with subtle shadows
- **Buttons**: Coral gradient for primary actions, smooth hover effects
- **Typography**: Clean hierarchy, proper spacing, readable fonts
- **Icons**: Cool Runners for system identity, appropriate icons for functions

## Quality Standards
- **Always run build & tests** after changes (all tests must pass)
- **Clean code formatting** with `dotnet format`
- **Optimize assets** and remove redundancies
- **Professional polish** in all visual elements
- **Error handling** with graceful fallbacks
- **Loading states** for better user experience
- **Responsive design** for different screen sizes

## Component Conventions
- Use `Components/Shared/CrudPage.razor` for CRUD flows (list, search, dialogs, actions)
- Use `Components/Shared/StatCard.razor` for dashboard metrics instead of ad‑hoc cards
- Navigation icons must be `MudIcon` (e.g., `Icons.Material.Filled.Home`), not Bootstrap icon classes
- Localize all labels, tooltips, and button text (`@L["Key"]`) and add keys in both resx files

## CI Expectations
- GitHub Actions already builds, tests, formats, and audits packages on PRs
- Keep builds warning-free; address MudBlazor analyzer warnings
- Prefer Portuguese-first UI with English fallback for all new strings

## User Preferences Summary
- Loves clean, professional design with coral/pink gradients
- Values real data over hardcoded demos
- Appreciates thorough testing and code quality
- Wants club identity respected but not overwhelming
- Prefers wide, easy-to-click navigation elements
- Expects enterprise-grade performance and polish
- Values efficiency and optimization over complexity

Please make sure to build and check for errors and warnings at the end.
