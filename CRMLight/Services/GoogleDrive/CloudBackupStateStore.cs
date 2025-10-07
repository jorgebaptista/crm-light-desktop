using System;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace CRMLight.Services.GoogleDrive;

public class CloudBackupStateStore
{
    private const string StatePreferenceKey = "CloudBackupState";
    private readonly GoogleDriveOptions options;

    public CloudBackupStateStore(GoogleDriveOptions options)
    {
        this.options = options;
    }

    public CloudBackupState Load()
    {
        var json = Preferences.Default.Get(StatePreferenceKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json))
        {
            return CreateDefault();
        }

        try
        {
            var state = JsonSerializer.Deserialize<CloudBackupState>(json);
            if (state is null)
            {
                return CreateDefault();
            }

            ApplyDefaults(state);
            return state;
        }
        catch
        {
            return CreateDefault();
        }
    }

    public void Save(CloudBackupState state)
    {
        ApplyDefaults(state);
        var json = JsonSerializer.Serialize(state);
        Preferences.Default.Set(StatePreferenceKey, json);
    }

    public void Clear()
    {
        Preferences.Default.Remove(StatePreferenceKey);
    }

    private CloudBackupState CreateDefault()
    {
        var state = new CloudBackupState
        {
            MinUploadIntervalSeconds = Math.Max(5, options.DefaultMinUploadIntervalSeconds),
            MaxStalenessSeconds = Math.Max(0, options.DefaultMaxStalenessSeconds),
            FileLocation = options.DefaultFileLocation,
            FileName = options.DefaultFileName,
            CheckRemoteOnStartup = options.DefaultCheckRemoteOnStartup
        };
        return state;
    }

    private void ApplyDefaults(CloudBackupState state)
    {
        if (state.MinUploadIntervalSeconds <= 0)
        {
            state.MinUploadIntervalSeconds = Math.Max(5, options.DefaultMinUploadIntervalSeconds);
        }

        if (string.IsNullOrWhiteSpace(state.FileName))
        {
            state.FileName = options.DefaultFileName;
        }

        if (state.MaxStalenessSeconds < 0)
        {
            state.MaxStalenessSeconds = Math.Max(0, options.DefaultMaxStalenessSeconds);
        }
    }
}
