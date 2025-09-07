using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CRMLight.Core.Services;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Authentication;
using Microsoft.Maui.Storage;

namespace CRMLight.Services.GoogleDrive;

public class GoogleDriveBackupService : ICloudBackupService
{
    private const string UserId = "crm-light-user";
    private readonly GoogleDriveOptions options;
    private readonly ILogger<GoogleDriveBackupService> logger;
    private readonly GoogleAuthorizationCodeFlow authFlow;
    private readonly SemaphoreSlim syncSemaphore = new(1, 1);
    private DriveService? driveService;
    private TokenResponse? currentToken;

    public event EventHandler? StatusChanged;

    public bool IsConnected { get; private set; }

    public bool IsSyncInProgress { get; private set; }

    public DateTimeOffset? LastSuccessfulSync { get; private set; }

    public GoogleDriveBackupService(GoogleDriveOptions options, ILogger<GoogleDriveBackupService> logger)
    {
        this.options = options;
        this.logger = logger;

        authFlow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = options.ClientId,
                ClientSecret = options.ClientSecret
            },
            Scopes = new[] { DriveService.Scope.DriveFile },
            DataStore = new SecureStorageDataStore(options.TokenStoreKey)
        });
    }

    public async Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (IsUsingPlaceholderCredentials())
        {
            logger.LogWarning("Google Drive credentials are placeholders. Configure real credentials before connecting.");
            return false;
        }

        try
        {
            var authUrl = authFlow.CreateAuthorizationCodeRequest(options.RedirectUri);

            var authResult = await WebAuthenticator.Default.AuthenticateAsync(new WebAuthenticatorOptions
            {
                Url = new Uri(authUrl.Build().AbsoluteUri),
                CallbackUrl = new Uri(options.RedirectUri)
            });

            if (authResult?.Properties is null || !authResult.Properties.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code))
            {
                logger.LogWarning("Google Drive authentication did not return an authorization code.");
                return false;
            }

            var token = await authFlow.ExchangeCodeForTokenAsync(UserId, code, options.RedirectUri, cancellationToken);
            await authFlow.DataStore.StoreAsync<TokenResponse>(UserId, token);
            currentToken = token;
            IsConnected = true;
            driveService = null; // Force recreation with fresh credential
            OnStatusChanged();
            logger.LogInformation("Google Drive connected and token stored.");
            return true;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to Google Drive.");
            return false;
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await authFlow.DataStore.DeleteAsync<TokenResponse>(UserId);
        currentToken = null;
        driveService = null;
        IsConnected = false;
        LastSuccessfulSync = null;
        Preferences.Default.Remove(options.FileIdPreferenceKey);
        OnStatusChanged();
    }

    public async Task UploadDatabaseAsync(CancellationToken cancellationToken = default)
    {
        if (!await EnsureCredentialAsync(cancellationToken))
        {
            return;
        }

        if (IsSyncInProgress)
        {
            return;
        }

        await syncSemaphore.WaitAsync(cancellationToken);
        try
        {
            IsSyncInProgress = true;
            OnStatusChanged();

            var service = await EnsureDriveServiceAsync(cancellationToken);
            if (service is null)
            {
                return;
            }

            var databasePath = ResolveDatabasePath();
            if (!System.IO.File.Exists(databasePath))
            {
                logger.LogWarning("Database file not found at path {Path}.", databasePath);
                return;
            }

            var tempPath = Path.Combine(FileSystem.CacheDirectory, $"{options.DatabaseFileName}.tmp");
            var tempDirectory = Path.GetDirectoryName(tempPath);
            if (!string.IsNullOrEmpty(tempDirectory))
            {
                System.IO.Directory.CreateDirectory(tempDirectory);
            }
            System.IO.File.Copy(databasePath, tempPath, overwrite: true);

            var fileId = await EnsureDriveFileAsync(service, cancellationToken);

            using var stream = new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.Read);

            var driveFile = new Google.Apis.Drive.v3.Data.File
            {
                Name = options.DatabaseFileName
            };

            FilesResource.UpdateMediaUpload request = service.Files.Update(driveFile, fileId, stream, "application/octet-stream");
            request.Fields = "id, modifiedTime";

            await request.UploadAsync(cancellationToken);

            var updated = request.ResponseBody;
            if (updated?.ModifiedTimeDateTimeOffset.HasValue == true)
            {
                LastSuccessfulSync = updated.ModifiedTimeDateTimeOffset.Value;
            }
            else
            {
                LastSuccessfulSync = DateTimeOffset.UtcNow;
            }

            try
            {
                System.IO.File.Delete(tempPath);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to delete temporary database copy after upload.");
            }

            OnStatusChanged();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to upload database to Google Drive.");
            throw;
        }
        finally
        {
            IsSyncInProgress = false;
            OnStatusChanged();
            syncSemaphore.Release();
        }
    }

    public async Task<DateTimeOffset?> GetRemoteLastModifiedAsync(CancellationToken cancellationToken = default)
    {
        if (!await EnsureCredentialAsync(cancellationToken))
        {
            return null;
        }

        var service = await EnsureDriveServiceAsync(cancellationToken);
        if (service is null)
        {
            return null;
        }

        var fileId = Preferences.Default.Get<string?>(options.FileIdPreferenceKey, null);
        if (string.IsNullOrWhiteSpace(fileId))
        {
            return null;
        }

        try
        {
            var file = await service.Files.Get(fileId).ExecuteAsync(cancellationToken);
            return file.ModifiedTimeDateTimeOffset;
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            Preferences.Default.Remove(options.FileIdPreferenceKey);
            logger.LogWarning("Stored Google Drive file id no longer exists.");
            return null;
        }
    }

    private async Task<bool> EnsureCredentialAsync(CancellationToken cancellationToken)
    {
        if (IsUsingPlaceholderCredentials())
        {
            return false;
        }

        currentToken ??= await authFlow.LoadTokenAsync(UserId, cancellationToken);
        if (currentToken is null)
        {
            IsConnected = false;
            OnStatusChanged();
            return false;
        }

        IsConnected = true;
        OnStatusChanged();
        return true;
    }

    private async Task<DriveService?> EnsureDriveServiceAsync(CancellationToken cancellationToken)
    {
        if (driveService != null)
        {
            return driveService;
        }

        var credential = await CreateCredentialAsync(cancellationToken);
        if (credential is null)
        {
            return null;
        }

        driveService = new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = options.ApplicationName
        });

        return driveService;
    }

    private async Task<UserCredential?> CreateCredentialAsync(CancellationToken cancellationToken)
    {
        currentToken ??= await authFlow.LoadTokenAsync(UserId, cancellationToken);
        if (currentToken is null)
        {
            IsConnected = false;
            OnStatusChanged();
            return null;
        }

        var credential = new UserCredential(authFlow, UserId, currentToken);
        if (credential.Token.IsStale)
        {
            var refreshed = await credential.RefreshTokenAsync(cancellationToken);
            if (!refreshed)
            {
                logger.LogWarning("Unable to refresh Google Drive access token.");
                IsConnected = false;
                OnStatusChanged();
                return null;
            }

            await authFlow.DataStore.StoreAsync<TokenResponse>(UserId, credential.Token);
            currentToken = credential.Token;
        }

        IsConnected = true;
        OnStatusChanged();
        return credential;
    }

    private async Task<string> EnsureDriveFileAsync(DriveService service, CancellationToken cancellationToken)
    {
        var storedId = Preferences.Default.Get<string?>(options.FileIdPreferenceKey, null);
        if (!string.IsNullOrWhiteSpace(storedId))
        {
            try
            {
                var file = await service.Files.Get(storedId).ExecuteAsync(cancellationToken);
                if (file != null)
                {
                    return storedId;
                }
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
            {
                Preferences.Default.Remove(options.FileIdPreferenceKey);
            }
        }

        var listRequest = service.Files.List();
        listRequest.Q = $"name = '{options.DatabaseFileName}' and trashed = false";
        listRequest.Spaces = "drive";
        listRequest.Fields = "files(id, name)";
        var list = await listRequest.ExecuteAsync(cancellationToken);
        var existing = list.Files?.FirstOrDefault();
        if (existing != null)
        {
            Preferences.Default.Set(options.FileIdPreferenceKey, existing.Id);
            return existing.Id;
        }

        var metadata = new Google.Apis.Drive.v3.Data.File
        {
            Name = options.DatabaseFileName
        };

        using var emptyStream = new MemoryStream();
        var createRequest = service.Files.Create(metadata, emptyStream, "application/octet-stream");
        createRequest.Fields = "id";
        await createRequest.UploadAsync(cancellationToken);
        var created = createRequest.ResponseBody ?? throw new InvalidOperationException("Unable to create Drive file for database backup.");
        Preferences.Default.Set(options.FileIdPreferenceKey, created.Id);
        return created.Id;
    }

    private static string ResolveDatabasePath()
    {
        var appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRMLight");
        Directory.CreateDirectory(appDataPath);
        return Path.Combine(appDataPath, "CRMLight.db");
    }

    private bool IsUsingPlaceholderCredentials()
    {
        static bool IsPlaceholder(string value) => string.IsNullOrWhiteSpace(value) || value.StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase);
        return IsPlaceholder(options.ClientId) || IsPlaceholder(options.ClientSecret);
    }

    private void OnStatusChanged() => StatusChanged?.Invoke(this, EventArgs.Empty);
}
