using CRMLight.Core.Data;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Services;
using CRMLight.Services.Env;
using CRMLight.Services.GoogleDrive;
using CRMLight.Services.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;
using System.Globalization;

namespace CRMLight;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
#if WINDOWS
        var webView2DataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            DatabasePathProvider.AppFolderName,
            "WebView2");

        Directory.CreateDirectory(webView2DataFolder);
        Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", webView2DataFolder);

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"));

        // Load .env overrides from app folder and user appdata (optional; no errors if missing)
        try
        {
            var exeDir = AppContext.BaseDirectory;
            var appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DatabasePathProvider.AppFolderName);
            var envPaths = new[] { Path.Combine(exeDir, ".env"), Path.Combine(appDataPath, ".env") };
            if (!DatabasePathProvider.IsDemo) EnvLoader.LoadFromFiles(envPaths);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading .env files: {ex.Message}");
        }

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddLocalization();

        // Configure logging to file (and debug in DEBUG)
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DatabasePathProvider.AppFolderName);
        var logsDir = Path.Combine(appData, "logs");
        Directory.CreateDirectory(logsDir);
        var logFilePath = Path.Combine(logsDir, $"app-{DateTime.Now:yyyyMMdd}.log");
        try
        {
            var toDelete = Directory.EnumerateFiles(logsDir, "app-*.log")
                .Select(p => new FileInfo(p))
                .OrderByDescending(f => f.CreationTimeUtc)
                .Skip(7);
            foreach (var f in toDelete) { try { f.Delete(); } catch { } }
        }
        catch { }
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(new CRMLight.Services.Logging.FileLoggerProvider(logFilePath,
#if DEBUG
            LogLevel.Debug
#else
            LogLevel.Information
#endif
        ));
#if DEBUG
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Information);
#else
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
#endif

        // Configure database
        ConfigureDatabase(builder.Services);

        // Register repositories
        builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // Register services
        RegisterServices(builder.Services);

        // Register ViewModels
        RegisterViewModels(builder.Services);

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();

        if (!DatabasePathProvider.IsDemo)
        {
            // Try to restore a missing local DB from Drive before EF opens it
            try
            {
                var drive = app.Services.GetRequiredService<GoogleDriveBackupService>();
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                // Execute on a thread-pool thread to avoid deadlocks on UI sync context
                Task.Run(() => drive.EnsureLocalDbFromCloudIfMissingAsync(cts.Token))
                    .GetAwaiter()
                    .GetResult();
            }
            catch { }
        }

        // Set culture based on installer language preference or default to pt-PT
        var cultureName = "pt-PT"; // Default to Portuguese (Portugal)
        try
        {
            // Check if installer saved a language preference in registry
            using var regKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\CRMLightDesktop");
            if (regKey != null)
            {
                var savedLanguage = regKey.GetValue("Language") as string;
                if (!string.IsNullOrWhiteSpace(savedLanguage))
                {
                    cultureName = savedLanguage;
                }
            }
        }
        catch { } // Silently ignore registry read errors

        var culture = new CultureInfo(cultureName);
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // Initialize database with error handling
        InitializeDatabase(app);

        if (DatabasePathProvider.IsDemo)
        {
            // Complete the isolated seed before the UI starts querying the database.
            Task.Run(async () =>
            {
                using var scope = app.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<DatabaseSeederService>().SeedDatabaseAsync();
            }).GetAwaiter().GetResult();
        }
        else
        {
            app.Services.GetRequiredService<CloudBackupStartupManager>().ScheduleStartupCheck();
        }

        // Start automatic status transition background service
        var statusTransitionService = app.Services.GetRequiredService<StatusTransitionBackgroundService>();
        statusTransitionService.Start();

        // Hook unhandled exceptions to log
        try
        {
            var rootLogger = app.Services.GetRequiredService<ILogger<MauiApp>>();
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                try { rootLogger.LogError(e.ExceptionObject as Exception, "Unhandled exception"); } catch { }
            };
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                try { rootLogger.LogError(e.Exception, "Unobserved task exception"); } catch { }
            };
        }
        catch { }

        return app;
#else
        throw new PlatformNotSupportedException("This application only supports Windows platform.");
#endif
    }

    private static void ConfigureDatabase(IServiceCollection services)
    {
        // Register a single source of truth for DB path and reuse it
        var dbPathProvider = new CRMLight.Services.DatabasePathProvider();
        var databasePath = dbPathProvider.GetDatabasePath();
        services.AddSingleton<CRMLight.Core.Services.IDatabasePathProvider>(dbPathProvider);

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            options.UseSqlite($"Data Source={databasePath}");
            var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
            options.UseLoggerFactory(loggerFactory);
#if DEBUG
            options.EnableSensitiveDataLogging(false);
#endif
            if (!DatabasePathProvider.IsDemo)
                options.AddInterceptors(serviceProvider.GetRequiredService<DriveSyncSaveChangesInterceptor>());
        });

        services.AddSingleton(new SqliteSnapshotService(databasePath));
    }

    private static void RegisterServices(IServiceCollection services)
    {
        // UI framework
        services.AddMudServices();

        // Domain services (business logic)
        RegisterDomainServices(services);

        // Infrastructure services (cross-cutting concerns)
        RegisterInfrastructureServices(services);
    }

    /// <summary>
    /// Registers core business logic services (scoped per request)
    /// </summary>
    private static void RegisterDomainServices(IServiceCollection services)
    {
        // Member management
        services.AddScoped<CRMLight.Core.Services.PersonService>();
        services.AddScoped<SocioRenewalService>();
        services.AddSingleton<CRMLight.Core.Services.AutomaticStatusTransitionService>();

        // Events and transactions
        services.AddScoped<EventoService>();
        services.AddScoped<TransactionService>();
        services.AddScoped<BalancoService>();

        // Equipment management
        services.AddScoped<EquipmentService>();

        // Receipt generation and management
        services.AddScoped<CRMLight.Core.Services.ReceiptService>();
        services.AddScoped<CRMLight.Services.Pdf.ReceiptPdfService>();
        services.AddScoped<CRMLight.Services.Pdf.IReceiptPdfService>(sp => sp.GetRequiredService<CRMLight.Services.Pdf.ReceiptPdfService>());
        services.AddScoped<CRMLight.Services.Pdf.ReceiptManager>();

        // Communication
        services.AddScoped<CRMLight.Services.BirthdayMessageService>();
    }

    /// <summary>
    /// Registers infrastructure services (singletons for app lifetime)
    /// </summary>
    private static void RegisterInfrastructureServices(IServiceCollection services)
    {
        // Configuration and settings
        services.AddSingleton<GoogleDriveOptions>();
        services.AddSingleton<SupportOptions>();
        services.AddSingleton<CRMLight.Services.Env.ClubProfileSettingsStore>();
        services.AddSingleton<CRMLight.Services.Env.PathRules>();

        // Receipt numbering (must be singleton for sequence consistency)
        services.AddSingleton<CRMLight.Services.ReceiptNumberService>();

        // Caching (singleton for app-wide cache)
        services.AddSingleton<CRMLight.Core.Caching.SimpleCacheService>();

        // Health checks
        services.AddScoped<CRMLight.Core.Health.IHealthCheck, CRMLight.Services.Health.DatabaseHealthCheck>();
        services.AddScoped<CRMLight.Core.Health.IHealthCheck, CRMLight.Services.Health.GoogleDriveHealthCheck>();
        services.AddSingleton<CRMLight.Core.Health.HealthCheckService>();

        // Cloud backup infrastructure
        services.AddSingleton<CloudBackupStateStore>();
        services.AddSingleton<GoogleDriveBackupService>();
        services.AddSingleton<ICloudBackupService>(sp => sp.GetRequiredService<GoogleDriveBackupService>());
        services.AddSingleton<IDatabaseSyncCoordinator, DatabaseSyncCoordinator>();
        services.AddSingleton<DriveSyncSaveChangesInterceptor>();
        services.AddSingleton<CloudBackupStartupManager>();

        // System services
        services.AddSingleton<CRMLight.Services.Env.DatabaseResetService>();
        services.AddSingleton<CRMLight.Services.Logging.LogExportService>();
        services.AddSingleton<CRMLight.Services.Files.FileAccessService>();
        services.AddScoped<DatabaseSeederService>();
        services.AddScoped<CsvExportService>();

        // Background services
        services.AddSingleton<StatusTransitionBackgroundService>();
    }

    /// <summary>
    /// Registers ViewModels for Blazor pages (scoped per navigation)
    /// </summary>
    private static void RegisterViewModels(IServiceCollection services)
    {
        // ViewModels
        services.AddScoped<PersonsViewModel>();
        services.AddScoped<EventosViewModel>();
        services.AddScoped<BalancoViewModel>();
        services.AddScoped<HomeViewModel>();
        services.AddScoped<EquipmentViewModel>();
        services.AddScoped<CRMLight.ViewModels.AttachmentsViewModel>();
    }

    private static void InitializeDatabase(MauiApp app)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            DatabaseInitializer.Initialize(dbContext);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Database initialization error: {ex.Message}");
        }
    }
}
