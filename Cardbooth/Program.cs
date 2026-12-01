using Cardbooth;
using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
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

await builder.Build().RunAsync();
