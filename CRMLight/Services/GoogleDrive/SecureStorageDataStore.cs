using System;
using System.Text.Json;
using System.Threading.Tasks;
using Google.Apis.Util.Store;
using Microsoft.Maui.Storage;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services.GoogleDrive;

public class SecureStorageDataStore : IDataStore
{
    private readonly string _keyPrefix;
    private readonly ILogger<SecureStorageDataStore> _logger;

    public SecureStorageDataStore(string keyPrefix, ILogger<SecureStorageDataStore> logger)
    {
        _keyPrefix = keyPrefix;
        _logger = logger;
    }
    private readonly string _keyPrefix;
    private readonly ILogger<SecureStorageDataStore> _logger;

    public SecureStorageDataStore(string keyPrefix, ILogger<SecureStorageDataStore> logger)
    {
        _keyPrefix = keyPrefix;
        _logger = logger;
    }

    private string GetKey(string key) => $"{_keyPrefix}_{key}";

    public Task ClearAsync()
    {
        // Global clearing is intentionally avoided to prevent wiping unrelated secrets.
        return Task.CompletedTask;
    }

    public Task DeleteAsync<T>(string key)
            // Log the exception for troubleshooting
            _logger.LogError(ex, "SecureStorage.Remove failed for key {StorageKey}", storageKey);
            Preferences.Default.Remove(storageKey);
        {
            SecureStorage.Default.Remove(storageKey);
        }
        catch (Exception ex)
        {
            // Log the exception for troubleshooting
            _logger.LogError(ex, "SecureStorage.Remove failed for key {StorageKey}", storageKey);
            Preferences.Default.Remove(storageKey);
        }
        return Task.CompletedTask;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
            // Log the exception for troubleshooting
            _logger.LogError(ex, "SecureStorage.GetAsync failed for key {StorageKey}", storageKey);
            json = Preferences.Default.Get(storageKey, default(string));
        {
            json = await SecureStorage.Default.GetAsync(storageKey);
        }
        catch (Exception ex)
        {
            // Log the exception for troubleshooting
            _logger.LogError(ex, "SecureStorage.GetAsync failed for key {StorageKey}", storageKey);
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
            // Log the exception for troubleshooting
            _logger.LogError(ex, "SecureStorage.SetAsync failed for key {StorageKey}", storageKey);
            Preferences.Default.Set(storageKey, json);
        {
            await SecureStorage.Default.SetAsync(storageKey, json);
        }
        catch (Exception ex)
        {
            // Log the exception for troubleshooting
            _logger.LogError(ex, "SecureStorage.SetAsync failed for key {StorageKey}", storageKey);
            Preferences.Default.Set(storageKey, json);
        }
    }
}
