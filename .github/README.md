# GitHub Actions CI/CD

This directory contains the CI/CD workflows for CRMLight.

## Workflows

### `.github/workflows/main.yml` - Complete CI Pipeline

This unified workflow runs all quality checks in parallel after building the solution.

#### Jobs Architecture

```text
Build (Debug + Release)
  ├─→ Test (Debug)
  ├─→ Coverage (Release)
  ├─→ Lint (Format Check)
  └─→ Security (Vulnerability Audit)
```

#### Job Details

##### 1. Build

- Runs on: `windows-latest`
- Builds both Debug and Release configurations
- Sets up .NET 9.0 + MAUI workload
- Caches NuGet packages for faster subsequent runs
- Injects OAuth defaults from secrets (if available)

##### 2. Test (runs in parallel after build)

- Executes all xUnit tests in Debug mode
- Uploads test results as artifacts (`.trx` format)
- Runs independently for quick test feedback

##### 3. Coverage (runs in parallel after build)

- Executes tests with code coverage collection (Release mode)
- Collects coverage from both test projects:
  - `CRMLight.Tests` → business logic tests
  - `CRMLight.UI.Tests` → UI component tests
- Generates comprehensive reports using ReportGenerator
- Enforces coverage threshold (currently **8%**)
- Adds coverage summary to GitHub job summary
- Uploads HTML coverage report as artifact

##### 4. Lint (runs in parallel after build)

- Verifies code formatting with `dotnet format`
- Ensures consistent code style across the codebase
- Fails if formatting violations are found

##### 5. Security (runs in parallel after build)

- Audits NuGet packages for known vulnerabilities
- Checks both direct and transitive dependencies
- Alerts on security issues

#### Coverage Reports

The coverage job generates three types of reports:

1. **Cobertura XML** - Raw coverage data for tools
2. **HTML Report** - Detailed interactive coverage browser
3. **Text Summary** - Quick overview added to job summary

**Coverage Thresholds:**

- Threshold is enforced on every PR/push to main
- Failing below threshold blocks the pipeline

**Viewing Coverage:**

- Summary appears in GitHub Actions job summary
- Full HTML report available as downloadable artifact
- Coverage trend visible across workflow runs

#### Secrets Required

The workflow needs the following GitHub secrets for OAuth functionality:

- `CRMLIGHT_GOOGLE_CLIENT_ID`
- `CRMLIGHT_GOOGLE_CLIENT_SECRET`
- `CRMLIGHT_GOOGLE_REDIRECT_URI` (optional, defaults to `http://localhost`)

These are injected into `oauth.defaults.json` during build for packaged OAuth credentials.

#### Triggers

- **Push** to `main` branch
- **Pull requests** targeting `main` branch

#### Performance Optimizations

- **NuGet caching**: Reduces restore time significantly
- **Parallel execution**: All checks (test, coverage, lint, security) run simultaneously
- **Targeted coverage**: Only runs on Release builds to save time
- **Workload caching**: MAUI workload installation cached between runs

## Local Development

### Running Coverage Locally

Use the provided PowerShell script:

```powershell
# Generate all reports (HTML + Summary)
./run-coverage.ps1

# Generate HTML report only
./run-coverage.ps1 -Format html

# Generate text summary only
./run-coverage.ps1 -Format summary

# Open HTML report in browser automatically
./run-coverage.ps1 -OpenReport
```

## Future Improvements

Potential enhancements for consideration:

- [ ] Add coverage trend tracking over time
- [ ] Integrate with Codecov or Coveralls for visualization
- [ ] Add performance benchmarking job
- [ ] Implement deployment job for releases
- [ ] Add mutation testing for better test quality metrics
- [ ] Cache MAUI workload installation
- [ ] Add job for updating test coverage badge in README
