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

            if (!includeDiagnostics)
            {
                ZipFile.CreateFromDirectory(logsDirectory, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
                logger.LogInformation("Logs exported to {ZipPath}", zipPath);
                await Task.CompletedTask;
                return zipPath;
            }

            // Include diagnostics: copy logs and add diagnostics.txt into a temp folder
            var tempDir = Path.Combine(FileSystem.CacheDirectory, $"logs-export-{stamp}");
            var tempLogs = Path.Combine(tempDir, "logs");
            Directory.CreateDirectory(tempLogs);

            foreach (var file in Directory.EnumerateFiles(logsDirectory, "app-*.log"))
            {
                var dest = Path.Combine(tempLogs, Path.GetFileName(file));
                File.Copy(file, dest, overwrite: true);
            }

            var diagPath = Path.Combine(tempDir, "diagnostics.txt");
            await File.WriteAllTextAsync(diagPath, BuildDiagnosticsText());

            ZipFile.CreateFromDirectory(tempDir, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);

            try { Directory.Delete(tempDir, recursive: true); } catch { }

            logger.LogInformation("Logs + diagnostics exported to {ZipPath}", zipPath);
            return zipPath;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to export logs");
            throw;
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

