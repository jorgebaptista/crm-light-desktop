using CRMLight.Data;
using CRMLight.Repositories;
using CRMLight.Services;
using CRMLight.Utils;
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
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(ConfigManager.GetConnectionString())
        );

        // Register Repositories
        builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // Register Services
        builder.Services.AddMudServices();
        builder.Services.AddScoped<SocioService>();
        builder.Services.AddScoped<ClienteService>();
        builder.Services.AddScoped<EventoService>();
        builder.Services.AddScoped<BalancoEventoService>(); // TODO remove
        builder.Services.AddScoped<BalancoService>();

        // Register ViewModels
        builder.Services.AddScoped<SociosViewModel>();
        builder.Services.AddScoped<ClientesViewModel>();
        builder.Services.AddScoped<EventosViewModel>();
        builder.Services.AddScoped<BalancoViewModel>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.EnsureDatabaseCreated();
        }

        return app;
    }
}