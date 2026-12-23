using System.Text.Json;

namespace CRMLight.Services.GoogleDrive;

public interface IKeyValueStore
{
    string Get(string key, string defaultValue = "");

    void Set(string key, string value);

    void Remove(string key);
}

public class CloudBackupStateStore(GoogleDriveOptions options, IKeyValueStore? store = null)
{
    private static string StatePreferenceKey => DatabasePathProvider.AppFolderName + "_CloudBackupState";
    private readonly GoogleDriveOptions options = options;
    private readonly IKeyValueStore? store = store;

    public CloudBackupState Load()
    {
        var json = store?.Get(StatePreferenceKey, string.Empty) ?? Preferences.Default.Get(StatePreferenceKey, string.Empty);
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
        if (store is not null)
            store.Set(StatePreferenceKey, json);
        else
            Preferences.Default.Set(StatePreferenceKey, json);
    }

    public static void Clear()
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
