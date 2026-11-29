using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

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
