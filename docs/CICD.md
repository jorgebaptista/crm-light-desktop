# GitHub Actions CI/CD

Automated workflows for CRMLight quality assurance and releases.

## Workflows

### `main.yml` - CI Pipeline

Runs on every push/PR to `main`:

```text
Build (Debug + Release)
  ├─→ Test (xUnit)
  ├─→ Coverage (8% threshold)
  ├─→ Lint (dotnet format)
  └─→ Security (NuGet audit)
```

View job details and secrets configuration in [`main.yml`](../.github/workflows/main.yml).

### `release.yml` - Automated Releases

Builds Inno Setup installers with semantic versioning:

- `feat:` commits → minor version bump
- `fix:` commits → patch version bump  
- `BREAKING CHANGE:` → major version bump

See [`release.yml`](../.github/workflows/release.yml) for implementation details.

## Local Development

**Run coverage locally**:

```powershell
./run-coverage.ps1          # Generate all reports
./run-coverage.ps1 -OpenReport  # Open in browser
```

For build/test commands, see the [main README](../README.md#for-developers).
