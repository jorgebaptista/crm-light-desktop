using CRMLight.Services.GoogleDrive;

namespace CRMLight.Tests.Services;

/// <summary>
/// Tests for ConnectedEmail persistence and handling in CloudBackupState/GoogleDriveBackupService.
/// </summary>
public class CloudBackupEmailTests
{
    [Fact]
    public void CloudBackupState_ConnectedEmail_DefaultsToNull()
    {
        // Arrange & Act
        var state = new CloudBackupState();

        // Assert
        Assert.Null(state.ConnectedEmail);
    }

    [Fact]
    public void CloudBackupState_ConnectedEmail_CanBeSet()
    {
        // Arrange
        var state = new CloudBackupState();

        // Act
        state.ConnectedEmail = "user@example.com";

        // Assert
        Assert.Equal("user@example.com", state.ConnectedEmail);
    }

    [Fact]
    public void CloudBackupState_ConnectedEmail_CanBeCleared()
    {
        // Arrange
        var state = new CloudBackupState { ConnectedEmail = "user@example.com" };

        // Act
        state.ConnectedEmail = null;

        // Assert
        Assert.Null(state.ConnectedEmail);
    }

    [Fact]
    public void CloudBackupStateStore_PersistsConnectedEmail()
    {
        // Arrange
        var store = new InMemoryKeyValueStore();
        var options = new GoogleDriveOptions
        {
            ClientId = "test-client-id",
            ClientSecret = "test-secret",
            TokenStoreKey = "test-token"
        };
        var stateStore = new CloudBackupStateStore(options, store);

        // Act - Save state with email
        var state = stateStore.Load();
        state.ConnectedEmail = "test@example.invalid";
        stateStore.Save(state);

        // Reload state from storage
        var reloadedState = stateStore.Load();

        // Assert
        Assert.Equal("test@example.invalid", reloadedState.ConnectedEmail);
    }

    [Fact]
    public void CloudBackupStateStore_ClearedEmail_PersistsAsNull()
    {
        // Arrange
        var store = new InMemoryKeyValueStore();
        var options = new GoogleDriveOptions
        {
            ClientId = "test-client-id",
            ClientSecret = "test-secret",
            TokenStoreKey = "test-token"
        };
        var stateStore = new CloudBackupStateStore(options, store);

        // Save state with email first
        var state = stateStore.Load();
        state.ConnectedEmail = "test@example.invalid";
        stateStore.Save(state);

        // Act - Clear email and save
        state.ConnectedEmail = null;
        stateStore.Save(state);

        // Reload state from storage
        var reloadedState = stateStore.Load();

        // Assert
        Assert.Null(reloadedState.ConnectedEmail);
    }

    [Fact]
    public void CloudBackupStateStore_Email_SurvivesMultipleSaveCycles()
    {
        // Arrange
        var store = new InMemoryKeyValueStore();
        var options = new GoogleDriveOptions
        {
            ClientId = "test-client-id",
            ClientSecret = "test-secret",
            TokenStoreKey = "test-token"
        };
        var stateStore = new CloudBackupStateStore(options, store);

        // Act - Multiple save/load cycles
        var state1 = stateStore.Load();
        state1.ConnectedEmail = "first@example.com";
        stateStore.Save(state1);

        var state2 = stateStore.Load();
        Assert.Equal("first@example.com", state2.ConnectedEmail);
        state2.ConnectedEmail = "second@example.com";
        stateStore.Save(state2);

        var state3 = stateStore.Load();

        // Assert
        Assert.Equal("second@example.com", state3.ConnectedEmail);
    }

    /// <summary>
    /// In-memory implementation of IKeyValueStore for testing.
    /// </summary>
    private class InMemoryKeyValueStore : IKeyValueStore
    {
        private readonly Dictionary<string, string> _storage = new();

        public string Get(string key, string defaultValue = "")
        {
            return _storage.TryGetValue(key, out var value) ? value : defaultValue;
        }

        public void Set(string key, string value)
        {
            _storage[key] = value;
        }

        public void Remove(string key)
        {
            _storage.Remove(key);
        }
    }
}
