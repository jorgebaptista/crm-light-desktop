using System;
using System.Text.Json;
using System.Threading.Tasks;
using Google.Apis.Util.Store;
using Microsoft.Maui.Storage;

namespace CRMLight.Services.GoogleDrive;

public class SecureStorageDataStore(string keyPrefix) : IDataStore
{
    private readonly string _keyPrefix = keyPrefix;

    private string GetKey(string key) => $"{_keyPrefix}_{key}";

    public Task ClearAsync()
    {
        // Global clearing is intentionally avoided to prevent wiping unrelated secrets.
        return Task.CompletedTask;
    }

    public Task DeleteAsync<T>(string key)
    {
        var storageKey = GetKey(key);
        try
        {
            SecureStorage.Default.Remove(storageKey);
        }
        catch (Exception)
        {
            Preferences.Default.Remove(storageKey);
        }
        return Task.CompletedTask;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        var storageKey = GetKey(key);
        string? json = null;
        try
        {
            json = await SecureStorage.Default.GetAsync(storageKey);
        }
        catch (Exception)
        {
            json = Preferences.Default.Get(storageKey, default(string));
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(json);
    }

    public async Task StoreAsync<T>(string key, T value)
    {
        var storageKey = GetKey(key);
        var json = JsonSerializer.Serialize(value);
        try
        {
            await SecureStorage.Default.SetAsync(storageKey, json);
        }
        catch (Exception)
        {
            Preferences.Default.Set(storageKey, json);
        }
    }
}
