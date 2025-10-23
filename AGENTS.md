# CRMLight – Agent Guidance

Purpose

- Define clear rules for AI coding agents working in this repo.
- Enforce consistency, localization, and professional quality.
- Require a clean build and passing tests before finishing any task.

Development Status

- **This app is in active development and has not been released to users yet.**
- Database migrations are NOT needed now; users can delete and recreate the DB during development.
- Schema migrations will be considered later when the app is deployed to real users.

Project Guardrails

- Tech stack: .NET 9, MAUI Blazor, MudBlazor 8.x, EF Core + SQLite.
- UI library: Use MudBlazor exclusively (no Bootstrap component libs).
- Domain naming: Portuguese models (Socio, Cliente, Evento). Keep names consistent.
- Money handling: Store as int cents; present as decimal euros.
- Date utilities: Use `CRMLight.Core.Utils.DateUtils` for birthdays and quota due dates.
- Reusable UI components:
  - `Components/Shared/CrudPage.razor` for CRUD shells.
  - `Components/Shared/EntityDetailCard.razor` + `EntityDetailSectionHeader.razor` + `EntityDetailField.razor` for expandable details.
  - `Components/Shared/ExpandableIdCell.razor` for ID/expand table cells.
  - `Components/Shared/CopyIconButton.razor` for clipboard actions.
  - `Components/Shared/EmailTextField.razor` for email inputs with built-in validation.
  - `Components/Shared/SectionSubtitle.razor` for section/sub-section headings.
  - `Components/Shared/StatCard.razor` (with `Variant`) for generic KPIs.
  - `Components/Shared/MoneyStatCard.razor` when representing currency KPIs.
  - `Components/Shared/ActionCard.razor` for icon + CTA cards.

Localization

- All UI strings must use `IStringLocalizer<CRMLight.Resources.Strings>`.
- Add keys to both `Resources/Strings.resx` (en) and `Resources/Strings.pt-PT.resx` (pt-PT).
- Resource keys use PascalCase (e.g., Movements, Participants, FeeDueDate).
- Never hardcode display text in Razor; prefer `@L["Key"]` throughout.

UI/Design Conventions

- Theme: use the coral brand palette configured in `MainLayout.razor` + `wwwroot/css/runners-theme.css`.
- Navigation: static sidebar with wide nav links, MudBlazor icons (`MudIcon`), not raw icon classes.
- KPIs: use `StatCard`/`MoneyStatCard` for tiles; do not build ad-hoc KPI markup.
- CRUD pages: implement via `CrudPage` with consistent labels, search, pagination, dialogs, and snackbars.
- Expanded records: wrap contents with `EntityDetailCard` and its companion components; adjust spacing only via CSS variables/classes rather than per-page overrides.
- Section subheadings: prefer `SectionSubtitle` instead of raw `MudText` for repeated subtitle styling.
- Avoid duplicate or unreferenced assets; prefer `Resources/Images/**` as source and reference via `wwwroot`.

Backend/Services

- Use the generic repository (`IGenericRepository<T>`, `GenericRepository<T>`) and thin services.
- Register services and view models in `MauiProgram.cs`.
- Do not add raw SQL; use EF Core only.
- **Quota Pricing**: Use `ClubProfileSettingsStore.Get().GetDefaultQuotaAmount(quotaType)` to retrieve default quota amounts. Never duplicate the switch logic for quota type to amount mapping - always use the helper method.

Coding Standards

- C# 12 features allowed; `Nullable` is enabled.
- Descriptive names; avoid one-letter variable names.
- Keep diffs minimal and focused; do not refactor unrelated areas UNLESS ASKED.
- Follow existing patterns (e.g., money conversion to cents/euros at boundaries).

Logging

- Add meaningful logging when implementing significant new features or operations.
- Use structured logging with appropriate log levels (Information, Warning, Error).
- Log key business operations, data modifications, and error scenarios.
- Include relevant context data (entity IDs, operation types, user actions).
- Use the existing logging infrastructure in `Services/Logging/` for consistency.
- Avoid logging sensitive information (passwords, personal data beyond IDs).

Tests

- Add/extend tests for new logic:
  - Unit tests in `CRMLight.Tests`.
  - UI component tests in `CRMLight.UI.Tests`.
- Use in-memory SQLite via `TestDbContextFactory` for data tests.
- Name tests `Method_Scenario_ExpectedResult`.

Required Workflow (Always)

1) Update localization keys for any new UI text (en + pt-PT).
2) Keep nomenclature and components consistent (StatCard/MoneyStatCard/CrudPage/localizer).
3) Run build and tests locally using the NUKE automation scripts:
  - `nuke full` (cross-platform .NET CLI)
  This will build the solution and run all tests in one step.
4) Fix all build errors and MudBlazor analyzer warnings (e.g., MUD0002) before finishing.
5) Ensure no unused or duplicate assets were introduced.

Pull Request Checklist

- Build succeeds with 0 errors, and tests pass.
- No analyzer warnings left in changed files (resolve or justify).
- New UI text is localized in both languages.
- New services/view models are registered and tested.
- UI adheres to theme, navigation, and component conventions.

Notes for Agents

- Prefer surgical changes; when larger refactors are warranted, propose a plan first.
- Respect Portuguese-first naming in models and UI strings while keeping English fallback.
- When in doubt about categories/filters, derive from existing data (e.g., Quotas from `TipoEvento` containing "Quota").

CI Expectations

- GitHub Actions runs build, test, format, and security audit on PRs.
- Keep builds warning-free; resolve MudBlazor analyzer warnings in changed files.
- Align with `.github/copilot-instructions.md` for detailed design and workflow context.

Important

- Reuse shared components wherever possible; if something feels unique, confirm it cannot be modeled with the existing shared set before adding new markup.
- MudBlazor components throughout the UI — do not mix other UI frameworks.
- Always use `IStringLocalizer` for UI text; never hardcode strings in Razor files.
- Follow the established folder structure and naming conventions for all new components and assets.
- Keep component logic encapsulated and avoid duplicating code across components.

Documentation

- Most things either do not need documentation or are documented in code.
- If you think something could really use documentation it most likely can be added as a paragraph in an existing doc file.
- Do not create new documentation files unless absolutely necessary.
- For any new documentation, follow the style and tone of existing docs. Make it concise and to the point. No overly verbose explanations.
- Prefer linking to official docs for third-party libraries rather than duplicating explanations.
