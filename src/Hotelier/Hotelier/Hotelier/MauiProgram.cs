using Microsoft.Extensions.Logging;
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

        // Add device-specific services used by the Hotelier.Shared project
        builder.Services.AddSingleton<IFormFactor, FormFactor>();
        builder.Services.AddSingleton<IRoomOccupancyService, InMemoryRoomOccupancyService>();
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
