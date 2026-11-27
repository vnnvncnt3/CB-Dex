using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Shared;

public partial class SiteHeader
{
    [Inject] private IAuthService AuthService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private SiteSettings Settings { get; set; } = default!;

    [Parameter] public bool ShowCustomerSections { get; set; } = true;

    private string VendorHref => AuthService.IsSignedIn ? "/vendor" : "/vendor/login";

    private async Task HandleSignOutAsync()
    {
        await AuthService.SignOutAsync();
        Navigation.NavigateTo("/vendor/login", replace: true);
    }
}
