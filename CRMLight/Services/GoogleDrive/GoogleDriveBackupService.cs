using CRMLight.Core.Configuration;
using CRMLight.Core.Constants;
using CRMLight.Core.Data;
using CRMLight.Core.Services;
using CRMLight.Services.Env;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Download;
using Google.Apis.Drive.v3;
using Google.Apis.Oauth2.v2;
using Google.Apis.Services;
using Google.Apis.Upload;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using System.Net;
using DriveFile = Google.Apis.Drive.v3.Data.File;
using IOFile = System.IO.File;

namespace CRMLight.Services.GoogleDrive;

public class GoogleDriveBackupService : ICloudBackupService
{
    private const string GoogleDriveUserId = "crm-light-user";
    private static readonly char[] PathSeparators = ['/', '\\'];
    private readonly GoogleDriveOptions options;
    private readonly ILogger<GoogleDriveBackupService> logger;
    private readonly GoogleAuthorizationCodeFlow authFlow;
    private readonly SqliteSnapshotService snapshotService;
    private readonly CloudBackupStateStore stateStore;
    private readonly SemaphoreSlim syncSemaphore = new(1, 1);
    private readonly Random jitter = new();
    private DriveService? driveService;
    private UserCredential? cachedCredential;
    private TokenResponse? currentToken;
    private CloudBackupState state;
    private CloudBackupConflictInfo? conflict;
    private CloudBackupStatus status;
    private SqliteSnapshotResult? lastSnapshot;
    private long bytesUploadedTotal;
    private int uploadCount;
    private DateTimeOffset? lastStartupRestoreUtc;

    private const string LockOwnerProp = "lock_owner";
    private const string LockExpiresProp = "lock_expires"; // unix seconds
    private string? connectedEmail;

    private static string MachineId
    {
        get
        {
            var raw = $"{Environment.MachineName}:{Environment.UserName}";
            var bytes = System.Text.Encoding.UTF8.GetBytes(raw);
            var hash = System.Security.Cryptography.SHA256.HashData(bytes);
            return Convert.ToHexString(hash);
        }
    }

    public event EventHandler? StatusChanged;

    public bool IsConnected => status.ConnectionState == CloudBackupConnectionState.Connected;
    public bool IsSyncInProgress => status.SyncState == CloudBackupSyncState.Syncing;
    public DateTimeOffset? LastSuccessfulSync => status.LastSuccessfulSyncUtc;
    public CloudBackupStatus CurrentStatus => status;
    public DateTimeOffset? LastStartupRestoreUtc => lastStartupRestoreUtc;
    public string? ConnectedEmail => connectedEmail;

    private readonly IDatabasePathProvider dbPathProvider;
    private readonly IServiceScopeFactory scopeFactory;

    public GoogleDriveBackupService(
        GoogleDriveOptions options,
        ILogger<GoogleDriveBackupService> logger,
        SqliteSnapshotService snapshotService,
        CloudBackupStateStore stateStore,
        IDatabasePathProvider dbPathProvider,
        IServiceScopeFactory scopeFactory)
    {
        this.options = options;
        this.logger = logger;
        this.snapshotService = snapshotService;
        this.stateStore = stateStore;
        this.dbPathProvider = dbPathProvider;
        this.scopeFactory = scopeFactory;

        authFlow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = options.ClientId,
                ClientSecret = options.ClientSecret
            },
            Scopes = [DriveService.Scope.DriveFile, Oauth2Service.Scope.UserinfoEmail],
            // Ensure we always receive (and keep) a refresh token so background sync can renew access silently.
            Prompt = "consent",
            IncludeGrantedScopes = true,
            DataStore = new SecureStorageDataStore(options.TokenStoreKey)
        });

        state = stateStore.Load();
        connectedEmail = state.ConnectedEmail; // Restore persisted email on startup
        status = CloudBackupStatus.Disconnected();
        UpdateStatus();
    }

    // Uploads an arbitrary file to Drive under a nested folder path inside My Drive.
    // Returns the created file id or null if not connected.
    public virtual async Task<string?> UploadAttachmentAsync(string localPath, IEnumerable<string> folderSegments, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(localPath))
            throw new FileNotFoundException("Attachment file not found", localPath);

        // Only proceed if we have a stored credential; do not prompt here.
        var credential = await CreateCredentialAsync(cancellationToken);
        if (credential is null)
        {
            logger.LogInformation("Skipping attachment upload because Drive is not connected.");
            return null;
        }

        var service = await EnsureDriveServiceAsync(cancellationToken);
        if (service is null) return null;

        var parentId = (string?)null;
        // Ensure nested path for attachments root (e.g., "CRMLight/Attachments")
        foreach (var seg in SplitPath(options.AttachmentsRootFolderName))
        {
            parentId = await EnsureDriveFolderAsync(service, seg, cancellationToken, parentId);
        }
        // Ensure nested folders under attachments root
        foreach (var seg in folderSegments)
        {
            if (string.IsNullOrWhiteSpace(seg)) continue;
            parentId = await EnsureDriveFolderAsync(service, seg, cancellationToken, parentId);
        }

        var meta = new DriveFile
        {
            Name = Path.GetFileName(localPath),
            Parents = string.IsNullOrWhiteSpace(parentId) ? null : new[] { parentId }
        };

        await using var stream = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var create = service.Files.Create(meta, stream, "application/pdf");
        create.Fields = "id, name";
        var result = await create.UploadAsync(cancellationToken);
        if (result.Status != UploadStatus.Completed)
        {
            logger.LogWarning("Attachment upload status: {Status}", result.Status);
            return null;
        }

        var created = create.ResponseBody;
        return created?.Id;
    }

    public async Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (IsUsingPlaceholderCredentials())
        {
            logger.LogWarning("Google Drive credentials are placeholders. Configure real credentials before connecting.");
            return false;
        }

        var previousEmail = state.ConnectedEmail;

        try
        {
            var existingToken = currentToken ?? await authFlow.LoadTokenAsync(GoogleDriveUserId, cancellationToken);
            var receiver = new LocalServerCodeReceiver();
            var installedApp = new AuthorizationCodeInstalledApp(authFlow, receiver);
            var credential = await installedApp.AuthorizeAsync(GoogleDriveUserId, cancellationToken);
            if (credential?.Token is null)
            {
                logger.LogWarning("Google Drive authentication did not return a token.");
                return false;
            }

            PreserveRefreshToken(credential.Token, existingToken);

            await authFlow.DataStore.StoreAsync<TokenResponse>(GoogleDriveUserId, credential.Token);
            currentToken = credential.Token;
            cachedCredential = credential;
            ResetDriveService();

            logger.LogInformation(
                "Google Drive auth token stored; refreshTokenPresent={HasRefreshToken}",
                !string.IsNullOrWhiteSpace(credential.Token.RefreshToken));

            var service = await EnsureDriveServiceAsync(cancellationToken);
            if (service is null)
            {
                return false;
            }

            // Fetch connected user's email
            await FetchUserEmailAsync(credential, cancellationToken);

            if (IsAccountSwitchDetected(previousEmail))
            {
                await HandleAccountSwitchAsync(service, cancellationToken);
            }

            var fileId = state.FileId ?? await EnsureDriveFileAsync(service, cancellationToken);
            state.FileId = fileId;
            await RefreshRemoteMetadataAsync(service, fileId, cancellationToken);
            state.ConsecutiveFailures = 0;
            state.LastError = null;
            stateStore.Save(state);
            UpdateStatus();
            return true;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to Google Drive.");
            state.LastError = ex.Message;
            stateStore.Save(state);
            UpdateStatus(CloudBackupConnectionState.ReauthRequired, CloudBackupSyncState.Error);
            return false;
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (currentToken?.AccessToken is not null)
            {
                await authFlow.RevokeTokenAsync(GoogleDriveUserId, currentToken.AccessToken, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to revoke Google token on disconnect.");
        }

        await authFlow.DataStore.DeleteAsync<TokenResponse>(GoogleDriveUserId);
        currentToken = null;
        cachedCredential = null;
        ResetDriveService();
        connectedEmail = null;
        // Keep persisted email to detect account changes on reconnect.
        conflict = null;
        lastSnapshot = null;
        state = stateStore.Load();
        state.FileId = null;
        state.LastRemoteMd5 = null;
        state.LastRemoteModifiedUtc = null;
        state.LastRemoteSizeBytes = null;
        state.LastError = null;
        state.LastSyncUtc = null;
        state.HasPendingChanges = false;
        stateStore.Save(state);
        UpdateStatus(CloudBackupConnectionState.Disconnected, CloudBackupSyncState.Idle);
    }

    public async Task UploadDatabaseAsync(CancellationToken cancellationToken = default)
    {
        state.HasPendingChanges = true;
        stateStore.Save(state);
        UpdateStatus();

        if (!await EnsureCredentialAsync(cancellationToken))
        {
            return;
        }

        var minInterval = TimeSpan.FromSeconds(Math.Max(5, state.MinUploadIntervalSeconds));
        var maxStaleness = TimeSpan.FromSeconds(Math.Max(0, state.MaxStalenessSeconds));
        if (state.LastSyncUtc.HasValue)
        {
            var sinceLast = DateTimeOffset.UtcNow - state.LastSyncUtc.Value;
            if (sinceLast < minInterval)
            {
                var forceDue = maxStaleness > TimeSpan.Zero && sinceLast >= maxStaleness;
                if (!forceDue)
                {
                    var wait = minInterval - sinceLast;
                    logger.LogInformation("Throttling Drive upload for {Delay} due to min interval.", wait);
                    try
                    {
                        await Task.Delay(wait, cancellationToken);
                    }
                    catch (TaskCanceledException)
                    {
                        return;
                    }
                }
            }
        }

        await syncSemaphore.WaitAsync(cancellationToken);
        try
        {
            UpdateStatus(connection: CloudBackupConnectionState.Connected, sync: CloudBackupSyncState.Syncing);
            state.LastAttemptUtc = DateTimeOffset.UtcNow;
            stateStore.Save(state);

            var service = await EnsureDriveServiceAsync(cancellationToken);
            if (service is null)
            {
                return;
            }

            // Removed mtime quick-escape; we always decide by snapshot MD5

            var fileId = state.FileId ?? await EnsureDriveFileAsync(service, cancellationToken);
            state.FileId = fileId;

            // Always snapshot to compute a consistent MD5 (WAL-safe)
            lastSnapshot = await snapshotService.CreateSnapshotAsync(cancellationToken);
            var snapshot = lastSnapshot;
            if (snapshot is null)
            {
                logger.LogWarning("Snapshot missing during upload; aborting.");
                return;
            }

            // Fetch remote metadata to decide action by MD5
            var remoteMeta = await GetDriveFileMetadataAsync(service, fileId, cancellationToken);

            // If the file was deleted on Drive, create a new one
            if (remoteMeta is null)
            {
                logger.LogInformation("Remote file no longer exists. Creating new backup file on Drive.");
                fileId = await EnsureDriveFileAsync(service, cancellationToken);
                state.FileId = fileId;
                stateStore.Save(state);
                // Re-fetch metadata for the new file
                remoteMeta = await GetDriveFileMetadataAsync(service, fileId, cancellationToken);
            }

            // Soft-lock: respect another machine's lease; otherwise acquire our own before push/pull
            if (HasValidLockFromAnotherMachine(remoteMeta, out _))
            {
                await ReplaceLocalWithBackupAndDownloadAsync(service, fileId, ".lease", cancellationToken);
                state.LastLocalSnapshotMd5 = remoteMeta!.Md5Checksum;
                state.LastRemoteMd5 = remoteMeta.Md5Checksum;
                state.LastSyncUtc = DateTimeOffset.UtcNow;
                state.HasPendingChanges = false;
                stateStore.Save(state);
                TryDeleteSnapshot(snapshot.Path);
                lastSnapshot = null;
                UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
                return;
            }

            // Try to acquire soft lock; if file vanished, bail and retry will create new file
            try
            {
                await SetSoftLockAsync(service, fileId, TimeSpan.FromSeconds(90), cancellationToken);
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
            {
                logger.LogWarning("File vanished while trying to acquire lock. Will retry on next sync.");
                state.FileId = null;
                stateStore.Save(state);
                TryDeleteSnapshot(snapshot.Path);
                lastSnapshot = null;
                UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
                return;
            }

            var lockAcquired = true;
            var remoteMd5 = remoteMeta?.Md5Checksum;
            var priorRemoteMd5 = state.LastRemoteMd5;
            var priorLocalMd5 = state.LastLocalSnapshotMd5;
            var localMd5 = snapshot.Md5;

            var localChanged = string.IsNullOrWhiteSpace(priorLocalMd5) || !string.Equals(localMd5, priorLocalMd5, StringComparison.OrdinalIgnoreCase);
            var remoteChanged = remoteMd5 != null && (string.IsNullOrWhiteSpace(priorRemoteMd5) || !string.Equals(remoteMd5, priorRemoteMd5, StringComparison.OrdinalIgnoreCase));

            if (localChanged && !remoteChanged)
            {
                // Protection: avoid overwriting a non-empty remote with a fresh/empty local
                // when we have never recorded a local snapshot MD5 (first-time local DB).
                var remoteSize = remoteMeta?.Size ?? state.LastRemoteSizeBytes;
                if (string.IsNullOrWhiteSpace(priorLocalMd5)
                    && !string.IsNullOrWhiteSpace(remoteMd5)
                    && remoteSize.HasValue
                    && remoteSize.Value > 0
                    && snapshot.SizeBytes < remoteSize.Value)
                {
                    // Prefer pulling from remote to keep data safe
                    await ReplaceLocalWithBackupAndDownloadAsync(service, fileId, ".protect", cancellationToken);
                    state.LastLocalSnapshotMd5 = remoteMd5;
                    state.LastRemoteMd5 = remoteMd5;
                    state.LastSyncUtc = DateTimeOffset.UtcNow;
                    state.HasPendingChanges = false;
                    stateStore.Save(state);
                    if (lockAcquired) await ClearSoftLockAsync(service, fileId, cancellationToken);
                    TryDeleteSnapshot(snapshot.Path);
                    lastSnapshot = null;
                    UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
                    return;
                }

                await UploadSnapshotAsync(service, fileId, snapshot, cancellationToken);
                state.HasPendingChanges = false;
                state.ConsecutiveFailures = 0;
                state.LastError = null;
                state.LastSyncUtc = DateTimeOffset.UtcNow;
                state.LastLocalSnapshotMd5 = localMd5;
                state.NextRetryUtc = null;
                await RefreshRemoteMetadataAsync(service, fileId, cancellationToken);
                stateStore.Save(state);

                conflict = null;
                lastSnapshot = null;
                bytesUploadedTotal += snapshot.SizeBytes;
                uploadCount++;
                if (lockAcquired) await ClearSoftLockAsync(service, fileId, cancellationToken);
                UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
                return;
            }

            if (!localChanged && remoteChanged)
            {
                // Remote changed, local didn’t: replace local from cloud, archive local DB
                await ReplaceLocalWithBackupAndDownloadAsync(service, fileId, ".remote", cancellationToken);
                state.LastLocalSnapshotMd5 = remoteMd5;
                state.LastRemoteMd5 = remoteMd5;
                state.LastSyncUtc = DateTimeOffset.UtcNow;
                state.HasPendingChanges = false;
                stateStore.Save(state);
                if (lockAcquired) await ClearSoftLockAsync(service, fileId, cancellationToken);
                TryDeleteSnapshot(snapshot.Path);
                lastSnapshot = null;
                UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
                return;
            }

            if (localChanged && remoteChanged)
            {
                // Both changed: keep both automatically → archive local snapshot, then pull remote
                ArchiveSnapshot(snapshot, ".conflict");
                await ReplaceLocalWithBackupAndDownloadAsync(service, fileId, ".conflict.pull", cancellationToken);
                state.LastLocalSnapshotMd5 = remoteMd5;
                state.LastRemoteMd5 = remoteMd5;
                state.LastSyncUtc = DateTimeOffset.UtcNow;
                state.HasPendingChanges = false;
                stateStore.Save(state);
                if (lockAcquired) await ClearSoftLockAsync(service, fileId, cancellationToken);
                lastSnapshot = null;
                UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
                return;
            }

            // Neither changed → nothing to do
            state.HasPendingChanges = false;
            stateStore.Save(state);
            if (lockAcquired) await ClearSoftLockAsync(service, fileId, cancellationToken);
            TryDeleteSnapshot(snapshot.Path);
            lastSnapshot = null;
            UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.Unauthorized)
        {
            logger.LogWarning(ex, "Google Drive returned 401. Attempting token refresh before requiring re-authentication.");

            try
            {
                var refreshedCredential = await CreateCredentialAsync(cancellationToken, forceRefresh: true);
                if (refreshedCredential is not null)
                {
                    await ScheduleRetryAsync(ex.Message);
                    return;
                }
            }
            catch (HttpRequestException refreshEx)
            {
                logger.LogWarning(refreshEx, "Network error while refreshing Google token after 401; scheduling retry.");
                await ScheduleRetryAsync(ex.Message);
                return;
            }
            catch (TaskCanceledException)
            {
                return;
            }
            catch (TokenResponseException refreshEx)
            {
                logger.LogWarning(refreshEx, "OAuth error while refreshing Google token after 401; requiring re-authentication.");
            }

            HandleReauthRequired(ex.Message);
        }
        catch (GoogleApiException ex) when (IsRetryable(ex.HttpStatusCode))
        {
            await ScheduleRetryAsync(ex.Message);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.Forbidden)
        {
            var reason = ex.Error?.Errors?.FirstOrDefault()?.Reason;
            if (reason is "userRateLimitExceeded" or "rateLimitExceeded" or "dailyLimitExceeded" or "quotaExceeded")
            {
                await ScheduleRetryAsync(ex.Message);
                return;
            }

            if (reason is "insufficientPermissions" or "accessNotConfigured" or "authError")
            {
                HandleReauthRequired(ex.Message);
                return;
            }

            await ScheduleRetryAsync(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to upload database to Google Drive.");
            await ScheduleRetryAsync(ex.Message);
        }
        finally
        {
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
        if (service is null || string.IsNullOrWhiteSpace(state.FileId))
        {
            return null;
        }

        var meta = await GetDriveFileMetadataAsync(service, state.FileId, cancellationToken);
        return meta?.ModifiedTimeDateTimeOffset;
    }

    public CloudBackupConflictInfo? GetPendingConflict() => conflict;

    public async Task ResolveConflictOverwriteRemoteAsync(CancellationToken cancellationToken = default)
    {
        if (conflict is null || lastSnapshot is null)
        {
            return;
        }

        await syncSemaphore.WaitAsync(cancellationToken);
        try
        {
            var service = await EnsureDriveServiceAsync(cancellationToken);
            if (service is null || state.FileId is null)
            {
                return;
            }

            await UploadSnapshotAsync(service, state.FileId, lastSnapshot, cancellationToken);
            state.HasPendingChanges = false;
            state.ConsecutiveFailures = 0;
            state.LastSyncUtc = DateTimeOffset.UtcNow;
            state.LastLocalSnapshotMd5 = lastSnapshot.Md5;
            conflict = null;
            await RefreshRemoteMetadataAsync(service, state.FileId, cancellationToken);
            stateStore.Save(state);
            TryDeleteSnapshot(lastSnapshot.Path);
            lastSnapshot = null;
            UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
        }
        finally
        {
            syncSemaphore.Release();
        }
    }

    public async Task ResolveConflictReplaceLocalAsync(CancellationToken cancellationToken = default)
    {
        if (state.FileId is null)
        {
            return;
        }

        var service = await EnsureDriveServiceAsync(cancellationToken);
        if (service is null)
        {
            return;
        }

        var databasePath = dbPathProvider.GetDatabasePath();
        var backupPath = databasePath + ".local.bak";
        IOFile.Copy(databasePath, backupPath, overwrite: true);

        await DownloadRemoteAsync(service, state.FileId, databasePath, cancellationToken);
        await RefreshRemoteMetadataAsync(service, state.FileId, cancellationToken);

        state.HasPendingChanges = false;
        state.LastLocalSnapshotMd5 = state.LastRemoteMd5;
        state.LastSyncUtc = DateTimeOffset.UtcNow;
        conflict = null;
        lastSnapshot = null;
        stateStore.Save(state);
        UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
    }

    public async Task ResolveConflictKeepBothAsync(CancellationToken cancellationToken = default)
    {
        if (state.FileId is null)
        {
            return;
        }

        var service = await EnsureDriveServiceAsync(cancellationToken);
        if (service is null)
        {
            return;
        }

        var backupFolder = Path.Combine(FileSystem.AppDataDirectory, "drive-backups");
        Directory.CreateDirectory(backupFolder);
        var targetPath = Path.Combine(backupFolder, $"{state.FileName}-{DateTime.UtcNow:yyyyMMddHHmm}.remote.sqlite");

        await DownloadRemoteAsync(service, state.FileId, targetPath, cancellationToken);

        lastSnapshot ??= await snapshotService.CreateSnapshotAsync(cancellationToken);

        await ResolveConflictOverwriteRemoteAsync(cancellationToken);
    }

    public Task<bool> CheckRemoteForNewerCopyAsync(bool force = false, CancellationToken ct = default)
    {
        return CheckRemoteForNewerCopyInternalAsync(force, ct);
    }

    private async Task<bool> CheckRemoteForNewerCopyInternalAsync(bool force, CancellationToken ct)
    {
        if ((!force && !state.CheckRemoteOnStartup) || !await EnsureCredentialAsync(ct) || string.IsNullOrWhiteSpace(state.FileId))
            return false;

        var service = await EnsureDriveServiceAsync(ct);
        if (service is null) return false;

        state.LastAttemptUtc = DateTimeOffset.UtcNow;
        stateStore.Save(state);

        // Snapshot + MD5
        var snap = await snapshotService.CreateSnapshotAsync(ct);
        if (snap is null) return false;
        var localMd5 = snap.Md5;

        var meta = await GetDriveFileMetadataAsync(service, state.FileId, ct);
        var remoteMd5 = meta?.Md5Checksum;
        var remoteSize = meta?.Size;

        if (remoteSize.HasValue && remoteSize.Value < 1024)
        {
            logger.LogInformation(
                "Skipping remote refresh because Drive backup is too small ({Size} bytes).",
                remoteSize.Value);
            TryDeleteSnapshot(snap.Path);
            return false;
        }

        if (!string.IsNullOrWhiteSpace(remoteMd5) && !string.Equals(remoteMd5, localMd5, StringComparison.OrdinalIgnoreCase))
        {
            await ReplaceLocalWithBackupAndDownloadAsync(service, state.FileId, ".startup", ct);
            state.LastLocalSnapshotMd5 = remoteMd5;
            state.LastRemoteMd5 = remoteMd5;
            state.LastSyncUtc = DateTimeOffset.UtcNow;
            state.HasPendingChanges = false;
            stateStore.Save(state);
            TryDeleteSnapshot(snap.Path);
            return true;
        }

        TryDeleteSnapshot(snap.Path);
        return false;
    }

    public async Task<string> ExportLocalCopyAsync(CancellationToken cancellationToken = default)
    {
        var exportFolder = Path.Combine(FileSystem.AppDataDirectory, "exports");
        Directory.CreateDirectory(exportFolder);
        var targetPath = Path.Combine(exportFolder, $"{state.FileName}-{DateTime.UtcNow:yyyyMMddHHmmss}.sqlite");
        IOFile.Copy(dbPathProvider.GetDatabasePath(), targetPath, overwrite: true);
        await Task.CompletedTask;
        logger.LogInformation("Local database exported to {Path}", targetPath);
        return targetPath;
    }

    public Task ForceRelinkAsync(CancellationToken cancellationToken = default)
    {
        state.FileId = null;
        conflict = null;
        lastSnapshot = null;
        stateStore.Save(state);
        UpdateStatus();
        return Task.CompletedTask;
    }

    public async Task RestoreFromCloudAsync(CancellationToken cancellationToken = default)
    {
        if (state.FileId is null)
        {
            throw new InvalidOperationException("No Drive file linked yet.");
        }

        var service = await EnsureDriveServiceAsync(cancellationToken);
        if (service is null)
        {
            return;
        }

        var databasePath = dbPathProvider.GetDatabasePath();
        var backup = databasePath + $".{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
        IOFile.Copy(databasePath, backup, overwrite: true);
        await DownloadRemoteAsync(service, state.FileId, databasePath, cancellationToken);
        state.LastError = null;
        state.HasPendingChanges = false;
        await RefreshRemoteMetadataAsync(service, state.FileId, cancellationToken);
        state.LastSyncUtc = DateTimeOffset.UtcNow;
        stateStore.Save(state);
        UpdateStatus();
    }

    /// <summary>
    /// Resets the cloud sync state, clearing cached file ID to force a fresh sync.
    /// Useful for troubleshooting sync issues after database deletions or migrations.
    /// </summary>
    public Task ResetSyncStateAsync(CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Resetting cloud sync state - will force fresh sync on next upload");

        // Clear the cached file ID to force EnsureDriveFileAsync to search/create
        state.FileId = null;
        state.LastRemoteMd5 = null;
        state.LastRemoteEtag = null;
        state.LastRemoteModifiedUtc = null;
        state.LastRemoteSizeBytes = null;
        state.LastLocalSnapshotMd5 = null;
        state.LastError = null;
        state.HasPendingChanges = false;
        state.ConsecutiveFailures = 0;
        stateStore.Save(state);

        UpdateStatus();
        return Task.CompletedTask;
    }

    private void TryDeleteSnapshot(string path)
    {
        try
        {
            if (IOFile.Exists(path))
            {
                IOFile.Delete(path);
            }
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Failed to delete snapshot {SnapshotPath}", path);
        }
    }

    public CloudBackupConfiguration GetConfiguration() => new(
        state.FileName,
        state.FileLocation,
        Math.Max(5, state.MinUploadIntervalSeconds),
        state.CheckRemoteOnStartup,
        Math.Max(0, state.MaxStalenessSeconds));

    private async Task DownloadRemoteAsync(DriveService service, string fileId, string targetPath, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var dbPath = dbPathProvider.GetDatabasePath();
        var isMainDatabase = string.Equals(targetPath, dbPath, StringComparison.OrdinalIgnoreCase);

        // Always download to a temp file first to avoid writing directly over a file that
        // may currently be in use. If we're replacing the main DB, we'll then swap atomically
        // with retries after clearing Sqlite pools.
        var tmpName = $"{Path.GetFileName(targetPath)}.downloading.{DateTime.UtcNow:yyyyMMddHHmmssfff}.tmp";
        var tempPath = string.IsNullOrEmpty(directory)
            ? tmpName
            : Path.Combine(directory, tmpName);

        try
        {
            await using (var tempStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var request = service.Files.Get(fileId);
                var progress = await request.DownloadAsync(tempStream, cancellationToken);
                if (progress.Status != DownloadStatus.Completed)
                {
                    throw new InvalidOperationException("Google Drive download did not complete successfully.");
                }
            }

            // Validate downloaded file before accepting it (especially for main database)
            if (isMainDatabase)
            {
                try
                {
                    ValidateDownloadedDatabase(tempPath);
                    await ReplaceFileWithRetryAsync(tempPath, targetPath, cancellationToken);
                }
                catch (InvalidOperationException ex)
                {
                    // Validation failed - delete the downloaded file and rethrow
                    // This ensures we don't leave an invalid file in place
                    logger.LogWarning(ex, "Database validation failed, rejecting download");
                    try { if (IOFile.Exists(tempPath)) IOFile.Delete(tempPath); } catch { }
                    throw;
                }
            }
            else
            {
                // Non-DB targets (exports/archives) can be copied directly
                IOFile.Copy(tempPath, targetPath, overwrite: true);
            }
        }
        finally
        {
            try { if (IOFile.Exists(tempPath)) IOFile.Delete(tempPath); } catch { }
        }
    }

    private async Task ReplaceLocalWithBackupAndDownloadAsync(DriveService service, string fileId, string suffix, CancellationToken cancellationToken)
    {
        var dbPath = dbPathProvider.GetDatabasePath();
        var backupPath = dbPath + $"{suffix}.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
        try
        {
            IOFile.Copy(dbPath, backupPath, overwrite: true);
        }
        catch { /* best-effort */ }
        await DownloadRemoteAsync(service, fileId, dbPath, cancellationToken);
    }

    private static void ArchiveSnapshot(SqliteSnapshotResult snapshot, string suffix)
    {
        try
        {
            var dir = Path.Combine(FileSystem.AppDataDirectory, "drive-backups");
            Directory.CreateDirectory(dir);
            var name = $"local{suffix}.{DateTime.UtcNow:yyyyMMddHHmmss}.sqlite";
            var target = Path.Combine(dir, name);
            if (IOFile.Exists(snapshot.Path))
            {
                IOFile.Move(snapshot.Path, target, overwrite: true);
            }
        }
        catch
        {
            // non-fatal
        }
    }

    private async Task UploadSnapshotAsync(DriveService service, string fileId, SqliteSnapshotResult snapshot, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await OpenSnapshotStreamWithRetryAsync(snapshot.Path, cancellationToken);
            var driveFile = new DriveFile
            {
                Name = state.FileName
            };

            var request = service.Files.Update(driveFile, fileId, stream, "application/octet-stream");
            request.Fields = "id, modifiedTime, md5Checksum, size";
            var result = await request.UploadAsync(cancellationToken);
            if (result.Status != UploadStatus.Completed)
            {
                throw new InvalidOperationException("Google Drive upload did not complete successfully.");
            }

            var response = request.ResponseBody;
            if (response != null)
            {
                state.LastRemoteModifiedUtc = response.ModifiedTimeDateTimeOffset;
                state.LastRemoteMd5 = response.Md5Checksum;
                state.LastRemoteSizeBytes = response.Size;
                stateStore.Save(state);
            }
        }
        finally
        {
            TryDeleteSnapshot(snapshot.Path);
        }
    }

    private static async Task<FileStream> OpenSnapshotStreamWithRetryAsync(string path, CancellationToken cancellationToken)
    {
        // File lock retry configuration - short delays since locks are typically brief
        var retryConfig = new RetryConfiguration
        {
            MaxAttempts = 20,
            BaseDelayMs = 50,
            MaxDelayMs = 2000
        };

        int attempts = 0;
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            }
            catch (IOException) when (attempts < retryConfig.MaxAttempts)
            {
                attempts++;
                await Task.Delay(retryConfig.GetDelay(attempts), cancellationToken);
                continue;
            }
        }
    }

    /// <summary>
    /// Validates that a downloaded database file is not empty and appears to be a valid SQLite database.
    /// Throws InvalidOperationException if validation fails.
    /// </summary>
    private void ValidateDownloadedDatabase(string filePath)
    {
        var fileInfo = new FileInfo(filePath);

        // Check 1: File must exist and not be empty
        if (!fileInfo.Exists || fileInfo.Length == 0)
        {
            logger.LogError("Downloaded database file is empty or missing: {Path}", filePath);
            throw new InvalidOperationException(
                "Downloaded database file is empty. This may indicate the file was deleted on Google Drive. " +
                "A new database will be initialized instead.");
        }

        // Check 2: File should be at least 1KB (SQLite header + minimal tables)
        // An empty SQLite database with no tables is still ~8KB
        if (fileInfo.Length < 1024)
        {
            logger.LogWarning(
                "Downloaded database file is suspiciously small ({Size} bytes): {Path}. " +
                "This likely indicates an incomplete or corrupted file.",
                fileInfo.Length, filePath);
            throw new InvalidOperationException(
                $"Downloaded database file is too small ({fileInfo.Length} bytes). " +
                "This may indicate a corrupted or incomplete download. A new database will be initialized instead.");
        }

        // Check 3: Verify SQLite magic header bytes
        try
        {
            var header = new byte[16];
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var bytesRead = fs.Read(header, 0, 16);
                if (bytesRead < 16)
                {
                    throw new InvalidOperationException("File is too small to contain SQLite header");
                }
            }

            // SQLite files start with "SQLite format 3\0"
            var expectedMagic = new byte[] { 0x53, 0x51, 0x4c, 0x69, 0x74, 0x65, 0x20, 0x66, 0x6f, 0x72, 0x6d, 0x61, 0x74, 0x20, 0x33, 0x00 };
            for (int i = 0; i < 16; i++)
            {
                if (header[i] != expectedMagic[i])
                {
                    logger.LogError(
                        "Downloaded file does not have SQLite magic header. Expected byte {Index}=0x{Expected:X2}, got 0x{Actual:X2}",
                        i, expectedMagic[i], header[i]);
                    throw new InvalidOperationException(
                        "Downloaded file is not a valid SQLite database (invalid header). " +
                        "A new database will be initialized instead.");
                }
            }
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            logger.LogError(ex, "Error validating downloaded database file: {Path}", filePath);
            throw new InvalidOperationException(
                "Failed to validate downloaded database file. A new database will be initialized instead.", ex);
        }

        logger.LogInformation(
            "Downloaded database file validated successfully: {Path}, Size: {Size} bytes",
            filePath, fileInfo.Length);
    }

    private static async Task ReplaceFileWithRetryAsync(string tempPath, string targetPath, CancellationToken cancellationToken)
    {
        // Ensure all pooled Microsoft.Data.Sqlite connections are closed before replacing the file
        // to avoid Windows file locking issues.
        var retryConfig = new RetryConfiguration
        {
            MaxAttempts = 40,
            BaseDelayMs = 50,
            MaxDelayMs = 2000
        };

        int attempts = 0;

        while (true)
        {
            try
            {
                SqliteConnection.ClearAllPools();

                // Prefer File.Replace when destination exists for atomic swap; fall back to Copy otherwise
                if (IOFile.Exists(targetPath))
                {
                    // Attempt atomic replace; no backup here as callers already created one when needed
                    IOFile.Replace(tempPath, targetPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
                }
                else
                {
                    IOFile.Copy(tempPath, targetPath);
                }
                return;
            }
            catch (IOException) when (attempts < retryConfig.MaxAttempts)
            {
                attempts++;
                await Task.Delay(retryConfig.GetDelay(attempts), cancellationToken);
                continue;
            }
        }
    }

    private async Task<DriveFile?> GetDriveFileMetadataAsync(DriveService service, string fileId, CancellationToken cancellationToken)
    {
        try
        {
            var request = service.Files.Get(fileId);
            request.Fields = "id, name, modifiedTime, md5Checksum, size, appProperties";
            return await request.ExecuteAsync(cancellationToken);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
        {
            logger.LogWarning("Google Drive file id {FileId} vanished. Will re-link on next sync.", fileId);
            state.FileId = null;
            stateStore.Save(state);
            return null;
        }
    }

    private static bool HasValidLockFromAnotherMachine(DriveFile? meta, out DateTimeOffset expiresUtc)
    {
        expiresUtc = default;
        var props = meta?.AppProperties;
        if (props == null) return false;
        if (!props.TryGetValue(LockOwnerProp, out var owner) || string.IsNullOrWhiteSpace(owner)) return false;
        if (owner == MachineId) return false;
        if (!props.TryGetValue(LockExpiresProp, out var exp) || !long.TryParse(exp, out var unix)) return false;
        expiresUtc = DateTimeOffset.FromUnixTimeSeconds(unix);
        return expiresUtc > DateTimeOffset.UtcNow;
    }

    private static async Task SetSoftLockAsync(DriveService svc, string fileId, TimeSpan lease, CancellationToken ct)
    {
        var props = new Dictionary<string, string>
        {
            [LockOwnerProp] = MachineId,
            [LockExpiresProp] = DateTimeOffset.UtcNow.Add(lease).ToUnixTimeSeconds().ToString()
        };
        var update = new DriveFile { AppProperties = props };
        var req = svc.Files.Update(update, fileId);
        req.Fields = "id, appProperties";
        await req.ExecuteAsync(ct);
    }

    private static async Task ClearSoftLockAsync(DriveService svc, string fileId, CancellationToken ct)
    {
        var props = new Dictionary<string, string>
        {
            [LockOwnerProp] = MachineId,
            [LockExpiresProp] = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()
        };
        var update = new DriveFile { AppProperties = props };
        var req = svc.Files.Update(update, fileId);
        req.Fields = "id, appProperties";
        await req.ExecuteAsync(ct);
    }

    private bool IsConflict(DriveFile remoteMeta)
    {
        if (!remoteMeta.ModifiedTimeDateTimeOffset.HasValue)
        {
            return false;
        }

        if (state.LastRemoteModifiedUtc is null)
        {
            return false;
        }

        var remoteModified = remoteMeta.ModifiedTimeDateTimeOffset.Value;
        return remoteModified > state.LastRemoteModifiedUtc.Value.AddSeconds(5) && !string.Equals(remoteMeta.Md5Checksum, state.LastRemoteMd5, StringComparison.OrdinalIgnoreCase);
    }

    private async Task RefreshRemoteMetadataAsync(DriveService service, string fileId, CancellationToken cancellationToken)
    {
        var meta = await GetDriveFileMetadataAsync(service, fileId, cancellationToken);
        if (meta is null)
        {
            return;
        }

        state.LastRemoteModifiedUtc = meta.ModifiedTimeDateTimeOffset;
        state.LastRemoteMd5 = meta.Md5Checksum;
        state.LastRemoteSizeBytes = meta.Size;
        stateStore.Save(state);
    }

    private async Task<DriveService?> EnsureDriveServiceAsync(CancellationToken cancellationToken)
    {
        var credential = await CreateCredentialAsync(cancellationToken);
        if (credential is null)
        {
            return null;
        }

        if (driveService != null)
        {
            return driveService;
        }

        driveService = new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = options.ApplicationName
        });

        return driveService;
    }

    private async Task<UserCredential?> CreateCredentialAsync(CancellationToken cancellationToken, bool forceRefresh = false)
    {
        if (cachedCredential is not null)
        {
            currentToken = cachedCredential.Token;
        }
        else
        {
            currentToken ??= await authFlow.LoadTokenAsync(GoogleDriveUserId, cancellationToken);
            if (currentToken is null)
            {
                UpdateStatus(CloudBackupConnectionState.Disconnected, CloudBackupSyncState.Idle);
                return null;
            }

            cachedCredential = new UserCredential(authFlow, GoogleDriveUserId, currentToken);
        }

        if (forceRefresh || cachedCredential.Token.IsStale)
        {
            var previousRefreshToken = cachedCredential.Token.RefreshToken;
            if (string.IsNullOrWhiteSpace(previousRefreshToken))
            {
                logger.LogWarning("Google Drive token refresh required but no refresh token is available.");
                HandleReauthRequired("Google Drive refresh token missing.");
                return null;
            }

            try
            {
                var refreshed = await cachedCredential.RefreshTokenAsync(cancellationToken);
                if (!refreshed)
                {
                    HandleReauthRequired("Unable to refresh Google Drive token.");
                    return null;
                }
            }
            catch (TokenResponseException ex)
            {
                var error = ex.Error?.Error ?? "unknown_error";
                if (string.Equals(error, "server_error", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(error, "temporarily_unavailable", StringComparison.OrdinalIgnoreCase))
                {
                    logger.LogWarning(ex, "Transient OAuth error while refreshing Google Drive token: {Error}", error);
                    throw;
                }

                logger.LogWarning(ex, "OAuth error while refreshing Google Drive token: {Error}", error);
                HandleReauthRequired($"OAuth error while refreshing Google Drive token: {error}");
                return null;
            }

            if (string.IsNullOrWhiteSpace(cachedCredential.Token.RefreshToken))
            {
                cachedCredential.Token.RefreshToken = previousRefreshToken;
            }

            await authFlow.DataStore.StoreAsync<TokenResponse>(GoogleDriveUserId, cachedCredential.Token);
            currentToken = cachedCredential.Token;
        }

        // Fetch email if we don't have it yet (e.g., on app restart)
        if (connectedEmail is null)
        {
            await FetchUserEmailAsync(cachedCredential, cancellationToken);
        }

        UpdateStatus(CloudBackupConnectionState.Connected, status.SyncState);
        return cachedCredential;
    }

    // Ensures the local DB is present by pulling from Drive if possible (no upload or file creation).
    // This is intended to run very early at app startup before EF opens the database file.
    public async Task<bool> EnsureLocalDbFromCloudIfMissingAsync(CancellationToken cancellationToken = default)
    {
        var dbPath = dbPathProvider.GetDatabasePath();
        if (IOFile.Exists(dbPath))
        {
            return false; // nothing to do
        }

        // Only attempt if we can silently create credentials (previous token exists)
        var credential = await CreateCredentialAsync(cancellationToken);
        if (credential is null)
        {
            return false;
        }

        // We must already have a linked Drive file id; do NOT create a new Drive file here.
        if (string.IsNullOrWhiteSpace(state.FileId))
        {
            return false;
        }

        var service = await EnsureDriveServiceAsync(cancellationToken);
        if (service is null)
        {
            return false;
        }

        try
        {
            await DownloadRemoteAsync(service, state.FileId!, dbPath, cancellationToken);
            await RefreshRemoteMetadataAsync(service, state.FileId!, cancellationToken);
            state.LastSyncUtc = DateTimeOffset.UtcNow;
            state.LastError = null;
            stateStore.Save(state);
            UpdateStatus(CloudBackupConnectionState.Connected, CloudBackupSyncState.Idle);
            lastStartupRestoreUtc = DateTimeOffset.UtcNow;
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to restore local database from Drive on startup.");
            return false;
        }
    }

    private async Task<bool> EnsureCredentialAsync(CancellationToken cancellationToken)
    {
        if (IsUsingPlaceholderCredentials())
        {
            return false;
        }

        currentToken ??= await authFlow.LoadTokenAsync(GoogleDriveUserId, cancellationToken);
        if (currentToken is null)
        {
            UpdateStatus(CloudBackupConnectionState.Disconnected, CloudBackupSyncState.Idle);
            return false;
        }

        UpdateStatus(CloudBackupConnectionState.Connected, status.SyncState);
        return true;
    }

    internal static bool IsAccountSwitchDetected(string? previousEmail, string? currentEmail)
    {
        if (string.IsNullOrWhiteSpace(previousEmail) || string.IsNullOrWhiteSpace(currentEmail))
        {
            return false;
        }

        return !string.Equals(previousEmail, currentEmail, StringComparison.OrdinalIgnoreCase);
    }

    private bool IsAccountSwitchDetected(string? previousEmail)
    {
        return IsAccountSwitchDetected(previousEmail, connectedEmail);
    }

    private async Task HandleAccountSwitchAsync(DriveService service, CancellationToken cancellationToken)
    {
        logger.LogWarning("Drive account change detected; resetting local database to match cloud.");
        ResetSyncStateForAccountSwitch();

        var existingFile = await FindExistingDriveFileAsync(service, cancellationToken);
        if (existingFile is not null && existingFile.Size.HasValue && existingFile.Size.Value >= 1024)
        {
            state.FileId = existingFile.Id;
            try
            {
                await ReplaceLocalWithBackupAndDownloadAsync(service, existingFile.Id, ".account", cancellationToken);
                await RefreshRemoteMetadataAsync(service, existingFile.Id, cancellationToken);
                state.LastLocalSnapshotMd5 = state.LastRemoteMd5;
                state.LastSyncUtc = DateTimeOffset.UtcNow;
                state.HasPendingChanges = false;
                state.LastError = null;
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarning(ex, "Remote backup invalid during account switch; resetting local database.");
                await ResetLocalDatabaseAsync(".account", cancellationToken);
            }
        }
        else
        {
            await ResetLocalDatabaseAsync(".account", cancellationToken);
        }

        stateStore.Save(state);
    }

    private void ResetSyncStateForAccountSwitch()
    {
        state.FileId = null;
        state.LastRemoteMd5 = null;
        state.LastRemoteEtag = null;
        state.LastRemoteModifiedUtc = null;
        state.LastRemoteSizeBytes = null;
        state.LastLocalSnapshotMd5 = null;
        state.LastSyncUtc = null;
        state.LastAttemptUtc = null;
        state.LastError = null;
        state.NextRetryUtc = null;
        state.HasPendingChanges = false;
        state.ConsecutiveFailures = 0;
        conflict = null;
        lastSnapshot = null;
    }

    private async Task<DriveFile?> FindExistingDriveFileAsync(DriveService service, CancellationToken cancellationToken)
    {
        string[] spaces = state.FileLocation == CloudBackupFileLocation.AppDataFolder
            ? ["appDataFolder"]
            : ["drive"];

        string? parentFolderId = null;
        if (state.FileLocation == CloudBackupFileLocation.MyDrive)
        {
            foreach (var seg in SplitPath(options.DriveFolderName))
            {
                parentFolderId = await EnsureDriveFolderAsync(service, seg, cancellationToken, parentFolderId);
            }
        }

        var escapedFileName = EscapeDriveQueryValue(state.FileName);
        var escapedParentFolderId = string.IsNullOrWhiteSpace(parentFolderId)
            ? null
            : EscapeDriveQueryValue(parentFolderId);

        var listRequest = service.Files.List();
        listRequest.Q = !string.IsNullOrWhiteSpace(escapedParentFolderId)
            ? $"name = '{escapedFileName}' and trashed = false and '{escapedParentFolderId}' in parents"
            : $"name = '{escapedFileName}' and trashed = false";
        listRequest.Spaces = string.Join(',', spaces);
        listRequest.Fields = "files(id, name, modifiedTime, md5Checksum, size)";
        var list = await listRequest.ExecuteAsync(cancellationToken);
        return list.Files?.FirstOrDefault();
    }

    private async Task ResetLocalDatabaseAsync(string suffix, CancellationToken cancellationToken)
    {
        logger.LogWarning("Resetting local database after Drive account change.");
        var dbPath = dbPathProvider.GetDatabasePath();

        TryBackupLocalDatabase(dbPath, suffix);

        SqliteConnection.ClearAllPools();
        await Task.Delay(DriveConstants.DatabaseLockTimeout, cancellationToken);

        DeleteLocalDatabaseFiles(dbPath);

        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        DatabaseInitializer.Initialize(dbContext);

        state.LastError = null;
        state.HasPendingChanges = false;
    }

    private void DeleteLocalDatabaseFiles(string dbPath)
    {
        if (string.IsNullOrWhiteSpace(dbPath))
        {
            return;
        }

        try
        {
            if (IOFile.Exists(dbPath))
            {
                IOFile.Delete(dbPath);
            }

            var walPath = $"{dbPath}-wal";
            if (IOFile.Exists(walPath))
            {
                IOFile.Delete(walPath);
            }

            var shmPath = $"{dbPath}-shm";
            if (IOFile.Exists(shmPath))
            {
                IOFile.Delete(shmPath);
            }

            if (IOFile.Exists(dbPath))
            {
                throw new IOException("Local database file could not be deleted.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to delete local database files after account change.");
            throw;
        }
    }

    private static void TryBackupLocalDatabase(string dbPath, string suffix)
    {
        try
        {
            if (IOFile.Exists(dbPath))
            {
                var backupPath = dbPath + $"{suffix}.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
                IOFile.Copy(dbPath, backupPath, overwrite: true);
            }
        }
        catch
        {
            // Best effort only.
        }
    }

    private async Task<string> EnsureDriveFileAsync(DriveService service, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(state.FileId))
        {
            return state.FileId;
        }

        string[] spaces = state.FileLocation == CloudBackupFileLocation.AppDataFolder
            ? ["appDataFolder"]
            : ["drive"];

        string? parentFolderId = null;
        if (state.FileLocation == CloudBackupFileLocation.MyDrive)
        {
            // Ensure nested path for backups root (e.g., "CRMLight/Backups")
            foreach (var seg in SplitPath(options.DriveFolderName))
            {
                parentFolderId = await EnsureDriveFolderAsync(service, seg, cancellationToken, parentFolderId);
            }
        }

        var escapedFileName = EscapeDriveQueryValue(state.FileName);
        var escapedParentFolderId = string.IsNullOrWhiteSpace(parentFolderId)
            ? null
            : EscapeDriveQueryValue(parentFolderId);

        var listRequest = service.Files.List();
        listRequest.Q = !string.IsNullOrWhiteSpace(escapedParentFolderId)
            ? $"name = '{escapedFileName}' and trashed = false and '{escapedParentFolderId}' in parents"
            : $"name = '{escapedFileName}' and trashed = false";
        listRequest.Spaces = string.Join(',', spaces);
        listRequest.Fields = "files(id, name, modifiedTime, md5Checksum, size)";
        var list = await listRequest.ExecuteAsync(cancellationToken);
        var existing = list.Files?.FirstOrDefault();
        if (existing != null)
        {
            state.FileId = existing.Id;
            state.LastRemoteMd5 = existing.Md5Checksum;
            state.LastRemoteModifiedUtc = existing.ModifiedTimeDateTimeOffset;
            state.LastRemoteSizeBytes = existing.Size;
            stateStore.Save(state);
            return existing.Id;
        }

        var metadata = new DriveFile
        {
            Name = state.FileName
        };

        if (state.FileLocation == CloudBackupFileLocation.AppDataFolder)
        {
            metadata.Parents = ["appDataFolder"];
        }
        else if (!string.IsNullOrWhiteSpace(parentFolderId))
        {
            metadata.Parents = [parentFolderId];
        }

        using var emptyStream = new MemoryStream();
        var createRequest = service.Files.Create(metadata, emptyStream, "application/octet-stream");
        createRequest.Fields = "id";
        await createRequest.UploadAsync(cancellationToken);
        var created = createRequest.ResponseBody ?? throw new InvalidOperationException("Unable to create Drive file for database backup.");
        state.FileId = created.Id;
        stateStore.Save(state);
        return created.Id;
    }

    private static async Task<string?> EnsureDriveFolderAsync(DriveService service, string name, CancellationToken cancellationToken, string? parentId = null)
    {
        // Find existing
        var list = service.Files.List();
        list.Q = parentId is null
            ? $"name = '{name.Replace("'", "\\'")}' and mimeType = 'application/vnd.google-apps.folder' and trashed = false"
            : $"name = '{name.Replace("'", "\\'")}' and mimeType = 'application/vnd.google-apps.folder' and trashed = false and '{parentId}' in parents";
        list.Spaces = "drive";
        list.Fields = "files(id, name)";
        var found = await list.ExecuteAsync(cancellationToken);
        var folder = found.Files?.FirstOrDefault();
        if (folder != null) return folder.Id;

        var meta = new DriveFile { Name = name, MimeType = "application/vnd.google-apps.folder" };
        if (parentId != null) meta.Parents = [parentId];
        var create = service.Files.Create(meta);
        create.Fields = "id, name";
        var created = await create.ExecuteAsync(cancellationToken);
        return created.Id;
    }

    private static string[] SplitPath(string path)
    {
        return (path ?? string.Empty)
            .Split(PathSeparators, StringSplitOptions.RemoveEmptyEntries);
    }

    private static string EscapeDriveQueryValue(string value)
    {
        return value.Replace("'", "\\'");
    }

    private static async Task<string> EnsureDriveFolderAsync(DriveService service, string folderName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(folderName)) folderName = "CRMLight";

        var listReq = service.Files.List();
        listReq.Q = $"mimeType = 'application/vnd.google-apps.folder' and name = '{folderName}' and trashed = false";
        listReq.Spaces = "drive";
        listReq.Fields = "files(id, name)";
        var list = await listReq.ExecuteAsync(cancellationToken);
        var folder = list.Files?.FirstOrDefault();
        if (folder != null) return folder.Id;

        var meta = new DriveFile
        {
            Name = folderName,
            MimeType = "application/vnd.google-apps.folder"
        };
        var create = service.Files.Create(meta);
        create.Fields = "id";
        var created = await create.ExecuteAsync(cancellationToken);
        return created.Id;
    }

    private Task ScheduleRetryAsync(string errorMessage)
    {
        state.ConsecutiveFailures++;
        var attempt = Math.Min(state.ConsecutiveFailures, 6);
        var delay = TimeSpan.FromMilliseconds(Math.Min(100 * Math.Pow(2, attempt), 10_000));
        var jitterMs = jitter.Next(0, 250);
        state.NextRetryUtc = DateTimeOffset.UtcNow.Add(delay).AddMilliseconds(jitterMs);
        state.LastError = errorMessage;
        state.HasPendingChanges = true;
        stateStore.Save(state);
        UpdateStatus(status.ConnectionState, CloudBackupSyncState.Error);

        var wait = state.NextRetryUtc.HasValue
            ? state.NextRetryUtc.Value - DateTimeOffset.UtcNow
            : (TimeSpan?)null;
        if (wait.HasValue && wait.Value > TimeSpan.Zero)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(wait.Value);
                    await UploadDatabaseAsync(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    // Background retry failures are logged and will be rescheduled on next change
                    logger.LogWarning(ex, "Scheduled retry upload failed after {DelaySeconds}s", wait.Value.TotalSeconds);
                }
            });
        }

        return Task.CompletedTask;
    }

    private void HandleReauthRequired(string errorMessage)
    {
        state.LastError = errorMessage;
        stateStore.Save(state);
        currentToken = null;
        cachedCredential = null;
        ResetDriveService();

        _ = Task.Run(async () =>
        {
            try
            {
                await authFlow.DataStore.DeleteAsync<TokenResponse>(GoogleDriveUserId);
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Failed to clear stored Google auth token after requiring re-authentication.");
            }
        });
        UpdateStatus(CloudBackupConnectionState.ReauthRequired, CloudBackupSyncState.Error);
    }

    private static bool IsRetryable(HttpStatusCode statusCode)
    {
        return statusCode == HttpStatusCode.TooManyRequests || (int)statusCode >= 500;
    }

    private bool IsUsingPlaceholderCredentials()
    {
        static bool IsPlaceholder(string value) => string.IsNullOrWhiteSpace(value) || value.StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase);
        return IsPlaceholder(options.ClientId) || IsPlaceholder(options.ClientSecret);
    }

    /// <summary>
    /// Fetches the connected user's email from Google OAuth2 userinfo endpoint.
    /// Persists the email to state storage for availability across app restarts.
    /// </summary>
    private async Task FetchUserEmailAsync(UserCredential credential, CancellationToken cancellationToken)
    {
        try
        {
            using var oauth2Service = new Oauth2Service(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = options.ApplicationName
            });
            var userInfo = await oauth2Service.Userinfo.Get().ExecuteAsync(cancellationToken);
            connectedEmail = userInfo?.Email;

            // Persist email to state storage for availability on app restart
            state.ConnectedEmail = connectedEmail;
            stateStore.Save(state);

            logger.LogInformation("Connected to Google Drive.");
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.Forbidden)
        {
            // Permission denied - userinfo.email scope may not be granted
            logger.LogWarning(
                "Permission denied when fetching user email. The userinfo.email scope may not be granted. Error: {Error}",
                ex.Message);
            connectedEmail = null;
            // Don't persist null - keep any previously stored email
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.Unauthorized)
        {
            // Token invalid or expired - this is unexpected since we just authenticated
            logger.LogError(ex, "Unauthorized when fetching user email. Token may be invalid.");
            connectedEmail = null;
        }
        catch (HttpRequestException ex)
        {
            // Network error - expected in offline scenarios
            logger.LogWarning("Network error when fetching user email: {Message}", ex.Message);
            // Keep previously persisted email if available
            connectedEmail ??= state.ConnectedEmail;
        }
        catch (TaskCanceledException)
        {
            // Request cancelled - keep previously persisted email
            connectedEmail ??= state.ConnectedEmail;
        }
        catch (Exception ex)
        {
            // Unexpected error - log as error for investigation
            logger.LogError(ex, "Unexpected error when fetching user email from Google.");
            connectedEmail = null;
        }
    }

    private void UpdateStatus(CloudBackupConnectionState? connection = null, CloudBackupSyncState? sync = null)
    {
        status = new CloudBackupStatus(
            connection ?? status.ConnectionState,
            sync ?? status.SyncState,
            state.LastSyncUtc,
            state.HasPendingChanges,
            state.LastError,
            conflict,
            state.LastAttemptUtc,
            state.NextRetryUtc,
            state.ConsecutiveFailures,
            bytesUploadedTotal,
            uploadCount);
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ResetDriveService()
    {
        var service = driveService;
        driveService = null;

        if (service is null)
        {
            return;
        }

        try
        {
            service.Dispose();
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Failed to dispose DriveService.");
        }
    }

    internal static void PreserveRefreshToken(TokenResponse token, TokenResponse? existingToken)
    {
        if (string.IsNullOrWhiteSpace(token.RefreshToken) &&
            !string.IsNullOrWhiteSpace(existingToken?.RefreshToken))
        {
            token.RefreshToken = existingToken.RefreshToken;
        }
    }
}
