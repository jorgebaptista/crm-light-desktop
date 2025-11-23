# Auto-Update Implementation Guide for CRMLight

**Status**: Future Phase | **Current Version**: 1.0.0 (Inno Setup, manual updates)

This document provides both strategic guidance (which approach to use) and tactical implementation (how to build it) for adding auto-update functionality to CRMLight.

## Quick Summary

**For v1.0.0**: Manual downloads work fine! Users download the new installer from GitHub Releases.

**For v1.1.0+**: Consider adding simple update checker that:

1. Checks GitHub API for new version on app startup
2. Shows MudBlazor notification if update available
3. Links to GitHub Releases download page
4. **Estimated effort**: 1-2 days of coding

**For v2.0.0+**: Optionally add automatic download/install using NetSparkle (full auto-update experience).

---

## Why Auto-Update?

- **User Experience**: Users get the latest features and bug fixes without manual downloads
- **Security**: Faster deployment of security patches
- **Adoption**: Higher percentage of users on current version
- **Support**: Easier to support when most users are on recent versions

---

## Update Strategies Comparison

### 1. WinSparkle (Recommended for Future)

**What it is**: A C++ library inspired by macOS Sparkle framework, designed specifically for Windows applications.

**Website**: https://winsparkle.org/  
**GitHub**: https://github.com/vslavik/winsparkle  
**License**: MIT (permissive)

**Pros:**

- ✅ Native Windows controls, looks professional
- ✅ Language-agnostic (C API, works with .NET via P/Invoke)
- ✅ Small footprint (single WinSparkle.dll)
- ✅ No additional runtime dependencies
- ✅ Thread-safe (runs in separate thread)
- ✅ Uses Appcasts (RSS-like XML feed) for release information
- ✅ Supports delta updates (only download changed files)
- ✅ Well-maintained, mature project
- ✅ Compatible with Inno Setup installers

**Cons:**

- ⚠️ Requires P/Invoke wrapper for .NET
- ⚠️ Need to host appcast.xml file alongside releases
- ⚠️ Manual integration (not NuGet package)

**Best for**: Applications that need native Windows feel and minimal dependencies

**Integration Complexity**: Medium (requires P/Invoke and appcast.xml generation)

---

### 2. Squirrel.Windows

**What it is**: A complete installation and update framework for Windows desktop apps, similar to ClickOnce but more reliable.

**Website**: https://github.com/Squirrel/Squirrel.Windows  
**License**: MIT

**Pros:**

- ✅ Complete .NET solution (NuGet package)
- ✅ Wizard-free installation (no UAC prompts)
- ✅ Background updates (doesn't interrupt users)
- ✅ Delta updates support
- ✅ Multiple release channels (Dev/Beta/Stable)
- ✅ Excellent .NET integration
- ✅ Used by major apps (Slack, GitHub Desktop, etc.)

**Cons:**

- ⚠️ **Project maintenance uncertain** (looking for maintainers as of 2024)
- ⚠️ Last release: September 2020 (v2.0.1)
- ⚠️ Would require significant refactoring (own installer format)
- ⚠️ Cannot be added to existing Inno Setup installers
- ⚠️ Larger footprint than WinSparkle

**Best for**: New projects starting from scratch where you control the entire install/update pipeline

**Integration Complexity**: High (requires replacing Inno Setup with Squirrel's packaging)

**Status**: 🔴 Not recommended due to maintenance concerns and incompatibility with current Inno Setup approach

---

### 3. NetSparkle (Sparkle for .NET)

**What it is**: A .NET port of the Sparkle/WinSparkle concept, pure managed code.

**GitHub**: https://github.com/NetSparkleUpdater/NetSparkle  
**NuGet**: `NetSparkleUpdater.SparkleUpdater`  
**License**: MIT

**Pros:**

- ✅ Pure .NET/C# implementation
- ✅ NuGet package (easy to integrate)
- ✅ Works with any installer type (Inno Setup, MSI, etc.)
- ✅ Customizable UI (WPF, WinForms, or custom)
- ✅ Supports appcasts (XML feed)
- ✅ Modern, actively maintained
- ✅ DSA signature verification for security

**Cons:**

- ⚠️ Requires .NET runtime (already needed by CRMLight)
- ⚠️ Slightly larger than WinSparkle
- ⚠️ Need to manage appcast.xml

**Best for**: .NET applications that want pure managed code solution

**Integration Complexity**: Low to Medium (NuGet package, some UI work)

---

### 4. Manual Update Check (Simple Approach)

**What it is**: Custom implementation using GitHub Releases API to check for updates.

**How it works**:

1. App queries GitHub Releases API on startup
2. Compares current version with latest release
3. Shows notification if update available
4. User clicks to download installer
5. Installer runs and updates the app

**Pros:**

- ✅ Full control over update logic
- ✅ No external dependencies
- ✅ Simple to implement (few hundred lines of code)
- ✅ Works with current Inno Setup installer
- ✅ Uses existing GitHub infrastructure

**Cons:**

- ⚠️ Manual user action required (not automatic)
- ⚠️ No delta updates
- ⚠️ More work to implement and test
- ⚠️ Need to handle edge cases yourself

**Best for**: Simple apps with infrequent updates, or as a starting point

**Integration Complexity**: Low (HTTP request + UI notification)

---

### 5. MSIX Auto-Update (Windows Store-style)

**What it is**: Microsoft's modern app packaging format with built-in update mechanism.

**Pros:**

- ✅ Built-in Windows update mechanism
- ✅ Differential updates
- ✅ Sandboxed security model
- ✅ Seamless user experience

**Cons:**

- ❌ Requires code signing certificate ($$$)
- ❌ Stricter security requirements
- ❌ Compatibility issues with some Windows APIs
- ❌ Complex packaging for self-contained .NET apps
- ❌ User confusion (not standard installer)

**Status**: 🔴 Previously attempted, **abandoned due to complexity and cost**

---

## Implementation Guide (Simple Approach)

### Step 1: Create Update Service (1-2 hours)

Create `Services/UpdateService.cs`:

```csharp
public class UpdateService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UpdateService> _logger;
    
    public UpdateService(HttpClient httpClient, ILogger<UpdateService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
    
    public async Task<UpdateInfo?> CheckForUpdatesAsync()
    {
        try
        {
            var response = await _httpClient.GetFromJsonAsync<GitHubRelease>(
                "https://api.github.com/repos/jorgebaptista/crm-light/releases/latest");
            
            if (response == null) return null;
            
            var latestVersion = new Version(response.TagName.TrimStart('v'));
            var currentVersion = new Version("1.0.0"); // Get from assembly
            
            if (latestVersion > currentVersion)
            {
                return new UpdateInfo(
                    Version: response.TagName,
                    DownloadUrl: response.HtmlUrl,
                    ReleaseNotes: response.Body,
                    PublishedAt: response.PublishedAt
                );
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check for updates");
            return null;
        }
    }
}

public record UpdateInfo(string Version, string DownloadUrl, string ReleaseNotes, DateTime PublishedAt);
public record GitHubRelease(string TagName, string Body, string HtmlUrl, DateTime PublishedAt);
```

### Step 2: Add Update Notification UI (1-2 hours)

Create `Components/Shared/UpdateNotification.razor`:

```razor
@inject UpdateService UpdateService
@inject ISnackbar Snackbar

@code {
    protected override async Task OnInitializedAsync()
    {
        var lastCheck = Preferences.Get("LastUpdateCheck", DateTime.MinValue);
        if (DateTime.UtcNow - lastCheck < TimeSpan.FromHours(24))
            return;
        
        var update = await UpdateService.CheckForUpdatesAsync();
        if (update != null)
        {
            Preferences.Set("LastUpdateCheck", DateTime.UtcNow);
            ShowUpdateNotification(update);
        }
    }
    
    private void ShowUpdateNotification(UpdateInfo update)
    {
        Snackbar.Add(
            $"Nova versão {update.Version} disponível!",
            Severity.Info,
            config =>
            {
                config.Action = "Transferir";
                config.ActionColor = Color.Primary;
                config.Onclick = _ =>
                {
                    // Open browser to download page
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = update.DownloadUrl,
                        UseShellExecute = true
                    });
                    return Task.CompletedTask;
                };
            });
    }
}
```

### Step 3: Register Services (5 minutes)

In `MauiProgram.cs`:

```csharp
builder.Services.AddHttpClient<UpdateService>();
```

### Step 4: Add to MainLayout (5 minutes)

In `MainLayout.razor`:

```razor
<UpdateNotification />
```

**Total Implementation Time**: ~3-4 hours

**What Users See**:

1. App checks for updates once per day on startup
2. If newer version exists, shows a notification: "Nova versão v1.1.0 disponível!"
3. User clicks "Transferir" button
4. Browser opens to GitHub Releases page
5. User downloads and runs new installer
6. Installer automatically upgrades while preserving data

**Testing Checklist**:

- [ ] Check shows notification when newer version available
- [ ] Check respects 24-hour cooldown
- [ ] Check handles no internet connection gracefully
- [ ] Button opens correct GitHub Releases URL
- [ ] Notification can be dismissed

---

## Recommended Approach

### Phase 1 (Current): Inno Setup without Auto-Update ✅

- GitHub workflow builds Inno Setup installer
- Manual user downloads and installs
- Simple, reliable, works today

### Phase 2 (Future): Add NetSparkle or Manual Update Check

- Integrate update checker into app
- Show notification when new version available
- Link to GitHub releases for download
- **Estimated effort**: 1-2 weeks

### Phase 3 (Optional): Full Auto-Update with WinSparkle or NetSparkle

- Automatic download of updates
- Install updates in background
- Restart app to apply updates
- **Estimated effort**: 2-4 weeks

---

## Implementation Considerations

### Security

- ✅ All strategies should verify signatures/checksums
- ✅ Use HTTPS for downloads
- ✅ Inno Setup installers are already self-contained and verifiable

### User Experience

- ⚙️ Check for updates max once per day
- ⚙️ Don't interrupt users with forced updates
- ⚙️ Allow "Remind me later" option
- ⚙️ Show release notes before updating

### Testing

- 🧪 Test update from v1.0 → v2.0 (major)
- 🧪 Test update from v1.0 → v1.1 (minor)
- 🧪 Test update from v1.0 → v1.0.1 (patch)
- 🧪 Test offline behavior (graceful failure)
- 🧪 Test update cancellation

---

## Decision Matrix

| Strategy | Complexity | Maintenance | Cost | Recommendation |
|----------|-----------|-------------|------|----------------|
| Manual GitHub Check | Low | Low | Free | ✅ **Best starting point** |
| NetSparkle | Medium | Low | Free | ✅ **Good long-term solution** |
| WinSparkle | Medium | Low | Free | ⚠️ Requires P/Invoke |
| Squirrel.Windows | High | High | Free | ❌ Unmaintained, requires refactor |
| MSIX | High | Medium | $$$ | ❌ Previously abandoned |

---

## Next Steps (When Ready)

1. ✅ **Completed**: Set up Inno Setup automated releases
2. ⏳ **Future**: Implement simple update checker using GitHub API
3. ⏳ **Future**: Add UI notification for available updates
4. ⏳ **Future**: Consider NetSparkle for full auto-update

---

## References

- WinSparkle: https://winsparkle.org/
- Squirrel.Windows: https://github.com/Squirrel/Squirrel.Windows
- NetSparkle: https://github.com/NetSparkleUpdater/NetSparkle
- GitHub Releases API: https://docs.github.com/en/rest/releases
- Semantic Versioning: https://semver.org/

---

**Note**: "WebInstall" is not a standard Windows installer/update strategy. It might refer to:
- ClickOnce deployment (web-based installer) - deprecated
- MSIX web installer - requires certificate and Microsoft Store
- Custom web-based download manager - not recommended

For CRMLight, the recommended path is **Inno Setup (current) → Manual Update Check (future) → NetSparkle (optional)**.

---

**Status**: Planning / Future Implementation  
**Current Version**: 1.0.0 (Inno Setup, no auto-update)  
**Target**: Phase 2 implementation in 2026 Q1
