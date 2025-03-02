using CRMLight.Data;
using CRMLight.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;

namespace CRMLight;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"));

        builder.Services.AddMauiBlazorWebView();

        // Register DbContext
        // TODO: This needs to be dynamic based on user choice
        string dbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRMLight.db");
        string connectionString = $"Data Source={dbPath}";

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite("Data Source=CRMLight.db")
        );

        // Register Services
        builder.Services.AddMudServices();

        // Register ViewModels
        builder.Services.AddSingleton<SociosViewModel>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}