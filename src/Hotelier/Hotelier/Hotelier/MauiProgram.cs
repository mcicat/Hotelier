using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Hotelier.Core.Services.Persistence;
using Hotelier.Shared.Services;
using Hotelier.Services;
using Hotelier.Core.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Hotelier.Shared.Extensions;

namespace Hotelier;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Configuration
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .AddEnvironmentVariables();

        builder.Services.AddSingleton<IFormFactor, FormFactor>();

        var roomOccupancyConnectionString = builder.Configuration.GetConnectionString("roomoccupancy");

        if (string.IsNullOrWhiteSpace(roomOccupancyConnectionString))
        {
            // Fall back to in-memory data when no connection string is provided (e.g., direct Maui run without AppHost)
            builder.Services.AddSingleton<IRoomOccupancyService, InMemoryRoomOccupancyService>();
        }
        else
        {
            builder.Services.AddSingleton<IRoomOccupancyService>(sp =>
                new PostgresRoomOccupancyService(
                    roomOccupancyConnectionString,
                    sp.GetRequiredService<ILogger<PostgresRoomOccupancyService>>(),
                    sp.GetRequiredService<ValidationRulesCollection>()));
        }
        builder.Services.AddDefaultValidationRules();

        builder.Services.AddAuthorizationCore();
        builder.Services.AddScoped<AuthenticationStateProvider, SimpleAuthenticationStateProvider>();
        builder.Services.AddScoped<IAuthService>(sp => (SimpleAuthenticationStateProvider)sp.GetRequiredService<AuthenticationStateProvider>());

        builder.Services.AddMauiBlazorWebView();

        builder.Logging.AddConsole();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
