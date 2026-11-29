using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Shared;

public partial class SiteHeader : IDisposable
{
    [Inject] private IAuthService AuthService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Parameter] public bool ShowCustomerSections { get; set; } = true;

    private string VendorHref => AuthService.IsSignedIn ? "/vendor" : "/vendor/login";

    protected override void OnInitialized()
    {
        AuthService.AuthStateChanged += OnAuthChanged;
    }

    public void Dispose()
    {
        AuthService.AuthStateChanged -= OnAuthChanged;
    }

    private void OnAuthChanged() => InvokeAsync(StateHasChanged);

    private async Task HandleSignOutAsync()
    {
        await AuthService.SignOutAsync();
        Navigation.NavigateTo("/vendor/login", replace: true);
    }
}
