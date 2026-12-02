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

// TODO: Swap Fake* registrations for real Supabase services during database integration.
builder.Services.AddSingleton<SiteSettings>();
builder.Services.AddSingleton<IVendorNotificationService, FakeVendorNotificationService>();
builder.Services.AddSingleton<FakeCardboothStore>();
builder.Services.AddScoped<IAvailabilityService, FakeAvailabilityService>();
builder.Services.AddScoped<IBookingService, FakeBookingService>();
builder.Services.AddScoped<IBlockService, FakeBlockService>();
builder.Services.AddScoped<IAuthService, FakeAuthService>();
builder.Services.AddScoped<ICardCatalogService, FakeCardCatalogService>();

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

await host.RunAsync();
