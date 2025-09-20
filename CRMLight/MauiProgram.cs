using CRMLight.Core.Data;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Services.GoogleDrive;
using CRMLight.Services.Env;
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
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"));

        // Load packaged oauth.defaults.json if present (bundled at build time)
        try { OAuthDefaultsLoader.LoadIfPresent(); } catch { }

        // Load .env overrides from app folder and user appdata (optional; no errors if missing)
        try
        {
            var exeDir = AppContext.BaseDirectory;
            var appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRMLight");
            var envPaths = new[] { Path.Combine(exeDir, ".env"), Path.Combine(appDataPath, ".env") };
            EnvLoader.LoadFromFiles(envPaths);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading .env files: {ex.Message}");
        }

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddLocalization();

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
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
#endif

        var app = builder.Build();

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

        // Set Portuguese culture as default
        var culture = new CultureInfo("pt-PT");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // Initialize database with error handling
        InitializeDatabase(app);

        // Schedule Drive startup health check
        var startupManager = app.Services.GetRequiredService<CloudBackupStartupManager>();
        startupManager.ScheduleStartupCheck();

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
#if DEBUG
            options.EnableSensitiveDataLogging(false);
            options.LogTo(message => System.Diagnostics.Debug.WriteLine($"EF Core: {message}"), LogLevel.Warning);
#endif
            var interceptor = serviceProvider.GetRequiredService<DriveSyncSaveChangesInterceptor>();
            options.AddInterceptors(interceptor);
        });

        services.AddSingleton(new SqliteSnapshotService(databasePath));
    }

    private static void RegisterServices(IServiceCollection services)
    {
        services.AddMudServices();
        services.AddScoped<SocioService>();
        services.AddScoped<ClienteService>();
        services.AddScoped<EventoService>();
        services.AddScoped<BalancoService>();
        services.AddScoped<CRMLight.Services.BirthdayMessageService>();
        services.AddScoped<EquipmentService>();

        services.AddSingleton<GoogleDriveOptions>();
        services.AddSingleton<CloudBackupStateStore>();
        services.AddSingleton<GoogleDriveBackupService>();
        services.AddSingleton<ICloudBackupService>(sp => sp.GetRequiredService<GoogleDriveBackupService>());
        services.AddSingleton<IDatabaseSyncCoordinator, DatabaseSyncCoordinator>();
        services.AddSingleton<DriveSyncSaveChangesInterceptor>();
        services.AddSingleton<CloudBackupStartupManager>();
    }

    private static void RegisterViewModels(IServiceCollection services)
    {
        services.AddScoped<SociosViewModel>();
        services.AddScoped<ClientesViewModel>();
        services.AddScoped<EventosViewModel>();
        services.AddScoped<BalancoViewModel>();
        services.AddScoped<HomeViewModel>();
        services.AddScoped<EquipmentViewModel>();
    }

    private static void InitializeDatabase(MauiApp app)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.Database.EnsureCreated();
            dbContext.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Database initialization error: {ex.Message}");
        }
    }
}
