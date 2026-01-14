using Hotelier.Shared.Extensions;
using Hotelier.Core.Services;
using Hotelier.Web.Components;
using Hotelier.Shared.Services;
using Hotelier.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Hotelier.Core.Services.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<AuthenticationStateProvider, SimpleAuthenticationStateProvider>();
builder.Services.AddScoped<IAuthService>(sp => (SimpleAuthenticationStateProvider)sp.GetRequiredService<AuthenticationStateProvider>());

var roomOccupancyConnectionString = builder.Configuration.GetConnectionString("roomoccupancy")
    ?? throw new InvalidOperationException("Connection string 'roomoccupancy' was not found.");

builder.Services.AddSingleton<IRoomOccupancyService>(sp =>
    new PostgresRoomOccupancyService(
        roomOccupancyConnectionString,
        sp.GetRequiredService<ILogger<PostgresRoomOccupancyService>>(),
        sp.GetRequiredService<ValidationRulesCollection>()));
// Add device-specific services used by the Hotelier.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddDefaultValidationRules();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(
        typeof(Hotelier.Shared._Imports).Assembly);

app.Run();
