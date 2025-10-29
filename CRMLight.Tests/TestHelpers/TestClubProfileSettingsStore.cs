using CRMLight.Services.Env;

namespace CRMLight.Tests.TestHelpers;

/// <summary>
/// Test-only implementation of ClubProfileSettingsStore that doesn't rely on MAUI Preferences API.
/// Returns default settings without requiring WinRT/COM activation.
/// Starts receipt numbering from 1 for predictable test assertions.
/// </summary>
public class TestClubProfileSettingsStore : ClubProfileSettingsStore
{
    private ClubProfileSettings _settings = new() { NextReceiptNumber = 1 };

    public override ClubProfileSettings Get() => _settings;

    public override void Save(ClubProfileSettings s) => _settings = s;
}
