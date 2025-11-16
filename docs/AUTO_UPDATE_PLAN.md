# CRMLight Auto-Update Implementation Plan (Phase 2)

## Overview

Implement automatic update checking and installation for CRMLight MSIX packages, making updates seamless for non-technical users.

---

## 🎯 Goals

1. **Auto-detect** new versions on startup
2. **Notify user** when updates are available
3. **One-click update** process (download + install)
4. **Silent in background** when app is up-to-date
5. **Work offline** (gracefully handle no internet)

---

## 🏗️ Architecture

### Components

```
┌─────────────────────────────────────────┐
│         CRMLight Application            │
├─────────────────────────────────────────┤
│  UpdateService (Background Task)        │
│    ├─ Check GitHub Releases API        │
│    ├─ Compare current vs latest        │
│    └─ Download MSIX if newer           │
│                                         │
│  UpdateNotification (UI)                │
│    ├─ MudBlazor Snackbar/Dialog        │
│    ├─ "Update Available" button        │
│    └─ Release notes preview            │
│                                         │
│  UpdateInstaller (Process Manager)      │
│    ├─ Download MSIX to temp            │
│    ├─ Close app gracefully             │
│    └─ Launch MSIX installer            │
└─────────────────────────────────────────┘
```

### Update Flow

```mermaid
graph TD
    A[App Starts] --> B{Check Last Check Time}
    B -->|> 24h ago| C[Query GitHub API]
    B -->|< 24h ago| Z[Skip Check]
    C --> D{New Version?}
    D -->|Yes| E[Show Snackbar Notification]
    D -->|No| Z
    E --> F{User Clicks Update}
    F -->|Yes| G[Download MSIX]
    F -->|Dismiss| H[Remind Tomorrow]
    G --> I[Close App]
    I --> J[Launch MSIX Installer]
    J --> K[User Installs]
    K --> L[App Restarts with New Version]
```

---

## 📝 Implementation Tasks

### Task 1: Update Service (`Services/UpdateService.cs`)

**Responsibilities:**
- Check GitHub Releases API every 24 hours
- Compare semantic versions
- Cache last check time in local storage
- Handle network failures gracefully

**Key Methods:**
```csharp
public class UpdateService
{
    Task<UpdateInfo?> CheckForUpdatesAsync();
    Task<string> DownloadUpdateAsync(string downloadUrl, IProgress<int> progress);
    void InstallUpdate(string msixPath);
    string GetCurrentVersion();
}

public record UpdateInfo(
    string Version,
    string DownloadUrl,
    string ReleaseNotes,
    DateTime PublishedAt
);
```

**GitHub API Endpoint:**
```
GET https://api.github.com/repos/jorgebaptista/crm-light/releases/latest

Response:
{
  "tag_name": "v1.2.0",
  "name": "CRMLight v1.2.0",
  "body": "Release notes...",
  "published_at": "2025-11-16T...",
  "assets": [
    {
      "name": "CRMLight-v1.2.0-x64.msix",
      "browser_download_url": "https://github.com/.../CRMLight-v1.2.0-x64.msix"
    }
  ]
}
```

**Version Comparison:**
```csharp
// Use SemVer library or custom comparison
var current = new Version("1.0.0");
var latest = new Version("1.2.0");
bool updateAvailable = latest > current;
```

**Local Storage (Preferences):**
```csharp
// Store last check time
Preferences.Set("LastUpdateCheck", DateTime.UtcNow);
Preferences.Set("DismissedVersion", "1.2.0"); // User clicked "remind later"
```

---

### Task 2: Update UI Component (`Components/Shared/UpdateNotification.razor`)

**Features:**
- MudBlazor Snackbar for non-intrusive notification
- "Update Available" button in app bar (optional badge)
- Dialog with release notes and download progress
- Skip version option

**Snackbar Example:**
```razor
<MudSnackbar @bind-IsOpen="_updateAvailable" 
             Severity="Severity.Info"
             ShowCloseIcon="true">
    <MudText>Version @_latestVersion is available!</MudText>
    <MudButton Color="Color.Primary" OnClick="ShowUpdateDialog">
        Update Now
    </MudButton>
    <MudButton Color="Color.Default" OnClick="RemindLater">
        Remind Tomorrow
    </MudButton>
</MudSnackbar>
```

**Dialog with Progress:**
```razor
<MudDialog>
    <DialogContent>
        <MudText>Downloading CRMLight v@_latestVersion...</MudText>
        <MudProgressLinear Value="_downloadProgress" />
        <MudMarkdown Value="@_releaseNotes" />
    </DialogContent>
</MudDialog>
```

---

### Task 3: Background Update Checker

**Startup Integration (`App.xaml.cs` or `MauiProgram.cs`):**
```csharp
public partial class App : Application
{
    private readonly UpdateService _updateService;
    
    protected override async void OnStart()
    {
        base.OnStart();
        
        // Check 5 seconds after startup (don't block UI)
        await Task.Delay(5000);
        await CheckForUpdatesAsync();
    }
    
    private async Task CheckForUpdatesAsync()
    {
        var lastCheck = Preferences.Get("LastUpdateCheck", DateTime.MinValue);
        if (DateTime.UtcNow - lastCheck < TimeSpan.FromHours(24))
            return; // Too soon
            
        try
        {
            var update = await _updateService.CheckForUpdatesAsync();
            if (update != null)
            {
                // Notify UI via event or messaging center
                MessagingCenter.Send(this, "UpdateAvailable", update);
            }
        }
        catch (Exception ex)
        {
            // Log silently, don't bother user
            _logger.LogWarning(ex, "Update check failed");
        }
    }
}
```

---

### Task 4: MSIX Installation Process

**Download & Install:**
```csharp
public async Task InstallUpdateAsync(UpdateInfo update)
{
    // 1. Download MSIX to temp folder
    var tempPath = Path.Combine(Path.GetTempPath(), $"CRMLight-{update.Version}.msix");
    await DownloadUpdateAsync(update.DownloadUrl, tempPath);
    
    // 2. Close current app instance
    Application.Current.Dispatcher.Dispatch(() =>
    {
        // Save any unsaved data
        MessagingCenter.Send(this, "PrepareForUpdate");
    });
    
    // 3. Launch MSIX installer
    var startInfo = new ProcessStartInfo
    {
        FileName = tempPath,
        UseShellExecute = true
    };
    Process.Start(startInfo);
    
    // 4. Exit current instance
    await Task.Delay(1000); // Give installer time to start
    Application.Current.Quit();
}
```

**Important Notes:**
- MSIX installer will **automatically replace** the old version
- Certificate must already be trusted (Phase 1 setup)
- User will see Windows UAC prompt (expected behavior)
- App will restart automatically after install

---

### Task 5: Settings Page Integration

**Add Update Settings:**
```razor
<!-- In SettingsPage.razor -->
<MudExpansionPanels>
    <MudExpansionPanel Text="Updates">
        <MudSwitch @bind-Checked="@_autoCheckUpdates" 
                   Label="Check for updates automatically" />
        
        <MudButton OnClick="CheckNow" 
                   StartIcon="@Icons.Material.Filled.Refresh">
            Check Now
        </MudButton>
        
        <MudText Typo="Typo.body2">
            Current Version: @_currentVersion
        </MudText>
        <MudText Typo="Typo.body2">
            Last Checked: @_lastCheckTime
        </MudText>
    </MudExpansionPanel>
</MudExpansionPanels>
```

---

## 🧪 Testing Plan

### Manual Testing

1. **Happy Path:**
   - Publish v1.0.0
   - Install on test machine
   - Publish v1.1.0
   - Start app → Should see update notification
   - Click "Update Now" → Should download and install
   - Verify v1.1.0 is running

2. **Edge Cases:**
   - No internet connection → Should skip check silently
   - GitHub API rate limit → Should retry later
   - Download interrupted → Should show error, retry option
   - User cancels install → Should dismiss notification
   - "Remind Tomorrow" → Should not show again for 24h

3. **Version Scenarios:**
   - Same version → No notification
   - Older version published → Should ignore (don't downgrade)
   - Pre-release version → Should skip (unless opt-in)

### Automated Testing

```csharp
[Fact]
public async Task CheckForUpdates_NewerVersionAvailable_ReturnsUpdateInfo()
{
    // Arrange
    var mockApi = new Mock<IGitHubApi>();
    mockApi.Setup(x => x.GetLatestReleaseAsync())
           .ReturnsAsync(new Release { TagName = "v1.2.0" });
    
    var service = new UpdateService(mockApi.Object, "1.0.0");
    
    // Act
    var result = await service.CheckForUpdatesAsync();
    
    // Assert
    Assert.NotNull(result);
    Assert.Equal("1.2.0", result.Version);
}
```

---

## 📦 Dependencies

**NuGet Packages:**
```xml
<!-- For HTTP requests to GitHub API -->
<PackageReference Include="System.Net.Http.Json" Version="9.0.0" />

<!-- For semantic version comparison -->
<PackageReference Include="Semver" Version="2.3.0" />

<!-- Already have for UI -->
<PackageReference Include="MudBlazor" Version="8.13.0" />
```

---

## 🔒 Security Considerations

1. **HTTPS Only:** Always use `https://` for GitHub API
2. **Verify Signatures:** MSIX signature verified by Windows automatically
3. **No Auto-Install:** Always require user confirmation
4. **Rate Limiting:** Cache checks (24h), respect GitHub API limits (60/hour unauthenticated)
5. **Error Handling:** Never crash app on update failure

---

## 🚀 Deployment Strategy

### Phase 2.1: Update Checking Only (Week 1)
- Implement `UpdateService`
- Add notification UI
- Test with manual releases
- **No auto-download yet**

### Phase 2.2: Download & Install (Week 2)
- Add download progress
- Implement MSIX launch
- Test update flow end-to-end
- **Beta test with 2-3 users**

### Phase 2.3: Settings & Polish (Week 3)
- Add settings page
- Implement "remind later" logic
- Add telemetry (optional)
- **Release to all users**

---

## 📊 Success Metrics

- **90%+ users on latest version** within 1 week of release
- **Zero failed updates** due to code issues
- **< 1 minute** from "Update Available" → "App Running New Version"
- **No complaints** about intrusive notifications

---

## 🔗 References

- [GitHub Releases API](https://docs.github.com/en/rest/releases/releases)
- [MSIX Package Installation](https://learn.microsoft.com/en-us/windows/msix/package/packaging-uwp-apps)
- [.NET MAUI Application Lifecycle](https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/app-lifecycle)
- [Semantic Versioning](https://semver.org/)

---

## 🎯 Next Steps

1. **Review this plan** with stakeholders
2. **Estimate effort** (3-4 weeks dev + test)
3. **Schedule Phase 2.1** start date
4. **Create GitHub Issues** for each task
5. **Assign owner** (probably you 😊)

---

**Created:** 2025-11-16  
**Status:** Planning  
**Priority:** High (user requested for production)  
**Estimated Effort:** 3-4 weeks (10-15 hours dev, 5 hours testing)
