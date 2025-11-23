# CRMLight Installer

Inno Setup configuration for Windows installers.

## For Users

Download from [GitHub Releases](https://github.com/jorgebaptista/crm-light/releases) and run the installer.

**Requirements**: Windows 10 version 1809+ (build 17763 or later)

## Automated Releases

GitHub Actions builds installers automatically on push to `main` with semantic versioning:

- `feat:` → Minor bump (1.0.0 → 1.1.0)
- `fix:` → Patch bump (1.0.0 → 1.0.1)
- `BREAKING CHANGE:` → Major bump (1.0.0 → 2.0.0)

See [`.github/workflows/release.yml`](../.github/workflows/release.yml) for implementation.

## Manual Build

Requires Inno Setup 6 and .NET 9 SDK:

```bash
# Build app (see main README for prerequisites)
dotnet publish CRMLight/CRMLight.csproj -c Release -f net9.0-windows10.0.19041.0 -p:RuntimeIdentifierOverride=win-x64 -p:WindowsPackageType=None --self-contained

# Compile installer
iscc installer/CRMLight-Setup.iss
```

Output: `installer/output/CRMLight-Setup-v{version}-x64.exe`

## Configuration

Edit [`CRMLight-Setup.iss`](CRMLight-Setup.iss) to customize installer behavior:

- Version: `#define MyAppVersion "1.0.0"`
- Install path: `DefaultDirName={autopf}\CRMLight`
- Languages: Portuguese (PT-PT, default), English, Brazilian Portuguese
- User data: `%LocalAppData%\CRMLight` (preserved on upgrades)

## Versioning

Version must match in both:

- `CRMLight/CRMLight.csproj` → `<ApplicationDisplayVersion>`
- `installer/CRMLight-Setup.iss` → `#define MyAppVersion`

GitHub Actions syncs these automatically when using conventional commits.
