using Cardbooth;
using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Cardbooth.Data;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

var supabaseUrl = builder.Configuration["Supabase:Url"];
var supabaseKey = builder.Configuration["Supabase:PublishableKey"];
if (string.IsNullOrWhiteSpace(supabaseUrl) || string.IsNullOrWhiteSpace(supabaseKey))
{
    throw new InvalidOperationException(
        "Supabase:Url and Supabase:PublishableKey must be set in wwwroot/appsettings.json.");
}

builder.Services.AddSingleton(sp =>
{
    var js = (IJSInProcessRuntime)sp.GetRequiredService<IJSRuntime>();
    return new Supabase.Client(supabaseUrl, supabaseKey, new Supabase.SupabaseOptions
    {
        AutoRefreshToken = true,
        AutoConnectRealtime = false,
        SessionHandler = new BrowserSessionPersistence(js)
    });
});

builder.Services.AddSingleton<SiteSettings>();
builder.Services.AddSingleton<IVendorNotificationService, SupabaseVendorNotificationService>();
builder.Services.AddScoped<IAvailabilityService, SupabaseAvailabilityService>();
builder.Services.AddScoped<IBookingService, SupabaseBookingService>();
builder.Services.AddScoped<IBlockService, SupabaseBlockService>();
builder.Services.AddScoped<IAuthService, SupabaseAuthService>();
builder.Services.AddSingleton<SupabaseCardCatalogService>();
builder.Services.AddSingleton<ICardCatalogService>(sp => sp.GetRequiredService<SupabaseCardCatalogService>());
builder.Services.AddSingleton<ISiteSettingsService, SupabaseSiteSettingsService>();

var host = builder.Build();

// Restore any saved vendor session BEFORE the first render, so a refresh doesn't look signed out.
try
{
    await host.Services.GetRequiredService<Supabase.Client>().InitializeAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Supabase initialization failed: {ex.Message}");
}

// Load the catalog cache, Christmas setting, and vendor notification listener before the first render.
await host.Services.GetRequiredService<SupabaseCardCatalogService>().RefreshAsync();
await host.Services.GetRequiredService<ISiteSettingsService>().LoadAsync();
await host.Services.GetRequiredService<IVendorNotificationService>().InitializeAsync();

await host.RunAsync();

