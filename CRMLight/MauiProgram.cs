using CRMLight.Core.Data;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Services.GoogleDrive;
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

        // Set Portuguese culture as default
        var culture = new CultureInfo("pt-PT");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // Initialize database with error handling
        InitializeDatabase(app);

        return app;
#else
        throw new PlatformNotSupportedException("This application only supports Windows platform.");
#endif
    }

    private static void ConfigureDatabase(IServiceCollection services)
    {
        string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRMLight");
        Directory.CreateDirectory(appDataPath);
        string databasePath = Path.Combine(appDataPath, "CRMLight.db");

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
        services.AddSingleton<GoogleDriveBackupService>();
        services.AddSingleton<ICloudBackupService>(sp => sp.GetRequiredService<GoogleDriveBackupService>());
        services.AddSingleton<IDatabaseSyncCoordinator, DatabaseSyncCoordinator>();
        services.AddSingleton<DriveSyncSaveChangesInterceptor>();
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
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Database initialization error: {ex.Message}");
        }
    }
}
