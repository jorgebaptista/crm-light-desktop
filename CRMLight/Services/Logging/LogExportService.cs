using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using CRMLight.Core.Services;
using CRMLight.Services.GoogleDrive;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;

namespace CRMLight.Services.Logging;

public class LogExportService
{
    private readonly ILogger<LogExportService> logger;
    private readonly string logsDirectory;
    private readonly IDatabasePathProvider dbPathProvider;
    private readonly CloudBackupStateStore stateStore;

    public LogExportService(ILogger<LogExportService> logger, IDatabasePathProvider dbPathProvider, CloudBackupStateStore stateStore)
    {
        this.logger = logger;
        this.dbPathProvider = dbPathProvider;
        this.stateStore = stateStore;
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRMLight");
        logsDirectory = Path.Combine(appData, "logs");
        Directory.CreateDirectory(logsDirectory);
    }

    public string GetLogsDirectory() => logsDirectory;

    public async Task<string> ExportLogsAsync(bool includeDiagnostics = false)
    {
        try
        {
            var exportRoot = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(exportRoot);
            var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            var zipPath = Path.Combine(exportRoot, $"logs-{stamp}.zip");
            if (File.Exists(zipPath)) File.Delete(zipPath);

            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                // Add log files with shared-read retries to avoid lock errors
                foreach (var file in Directory.EnumerateFiles(logsDirectory, "app-*.log"))
                {
                    var entryName = Path.GetFileName(file);
                    await AddFileToArchiveWithRetryAsync(archive, file, entryName);
                }

                if (includeDiagnostics)
                {
                    var diagEntry = archive.CreateEntry("diagnostics.txt");
                    await using var diagStream = diagEntry.Open();
                    var text = BuildDiagnosticsText();
                    var bytes = System.Text.Encoding.UTF8.GetBytes(text);
                    await diagStream.WriteAsync(bytes, 0, bytes.Length);
                }
            }

            logger.LogInformation("Logs exported to {ZipPath}", zipPath);
            return zipPath;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to export logs");
            throw;
        }
    }

    // Creates a zip in the temp/cache directory for ephemeral sharing (e.g., email attachment)
    public Task<string> CreateLogsZipInTempAsync(bool includeDiagnostics = true)
    {
        var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var tempRoot = Path.Combine(FileSystem.CacheDirectory, "crmlight-exports");
        Directory.CreateDirectory(tempRoot);
        var zipPath = Path.Combine(tempRoot, $"logs-{stamp}.zip");

        return Task.Run(async () =>
        {
            try
            {
                if (File.Exists(zipPath)) try { File.Delete(zipPath); } catch { }
                using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                {
                    foreach (var file in Directory.EnumerateFiles(logsDirectory, "app-*.log"))
                    {
                        var entryName = Path.GetFileName(file);
                        await AddFileToArchiveWithRetryAsync(archive, file, entryName);
                    }

                    if (includeDiagnostics)
                    {
                        var diagEntry = archive.CreateEntry("diagnostics.txt");
                        await using var diagStream = diagEntry.Open();
                        var text = BuildDiagnosticsText();
                        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
                        await diagStream.WriteAsync(bytes, 0, bytes.Length);
                    }
                }

                logger.LogInformation("Temp logs zip created at {ZipPath}", zipPath);
                return zipPath;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to create temp logs zip");
                throw;
            }
        });
    }

    private static async Task AddFileToArchiveWithRetryAsync(ZipArchive archive, string sourcePath, string entryName)
    {
        const int maxAttempts = 20;
        const int baseDelayMs = 50;
        var attempts = 0;

        while (true)
        {
            try
            {
                var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                await using var entryStream = entry.Open();
                await using var src = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                await src.CopyToAsync(entryStream);
                return;
            }
            catch (IOException) when (attempts < maxAttempts)
            {
                attempts++;
                await Task.Delay(baseDelayMs * attempts);
                continue;
            }
        }
    }

    private string BuildDiagnosticsText()
    {
        var sb = new System.Text.StringBuilder();
        var now = DateTimeOffset.Now;
        var asm = Assembly.GetExecutingAssembly().GetName();
        var dbPath = dbPathProvider.GetDatabasePath();
        var dbExists = File.Exists(dbPath);
        long dbSize = 0;
        try { if (dbExists) dbSize = new FileInfo(dbPath).Length; } catch { }

        sb.AppendLine($"Diagnostics generated: {now:O}");
        sb.AppendLine($"App: {asm.Name} v{asm.Version}");
        sb.AppendLine($"OS: {Environment.OSVersion} ({RuntimeInformation.OSArchitecture})");
        sb.AppendLine($"Process: {RuntimeInformation.ProcessArchitecture}");
        sb.AppendLine($"DB Path: {dbPath}");
        sb.AppendLine($"DB Exists: {dbExists}");
        sb.AppendLine($"DB Size: {dbSize} bytes");

        try
        {
            var state = stateStore.Load();
            sb.AppendLine();
            sb.AppendLine("CloudBackupState (sanitized):");
            string Mask(string? s) => string.IsNullOrEmpty(s) ? "" : (s.Length <= 6 ? new string('*', s.Length) : new string('*', s.Length - 4) + s[^4..]);
            sb.AppendLine($"  FileName: {state.FileName}");
            sb.AppendLine($"  FileLocation: {state.FileLocation}");
            sb.AppendLine($"  CheckRemoteOnStartup: {state.CheckRemoteOnStartup}");
            sb.AppendLine($"  LastSyncUtc: {state.LastSyncUtc}");
            sb.AppendLine($"  LastAttemptUtc: {state.LastAttemptUtc}");
            sb.AppendLine($"  HasPendingChanges: {state.HasPendingChanges}");
            sb.AppendLine($"  ConsecutiveFailures: {state.ConsecutiveFailures}");
            sb.AppendLine($"  LastError: {state.LastError}");
            sb.AppendLine($"  LastRemoteMd5: {Mask(state.LastRemoteMd5)}");
            sb.AppendLine($"  FileId: {Mask(state.FileId)}");
        }
        catch { }

        return sb.ToString();
    }
}
