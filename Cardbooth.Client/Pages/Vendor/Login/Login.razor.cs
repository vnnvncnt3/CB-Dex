using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Pages.Vendor.Login;

public partial class Login
{
    private readonly VendorLoginFormModel _form = new();
    private string? _loginError;
    private bool _submitting;

    [Inject] private IAuthService AuthService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private static string FakeEmail => FakeAuthService.DemoEmail;
    private static string FakePassword => FakeAuthService.DemoPassword;

    protected override void OnInitialized()
    {
        if (AuthService.IsSignedIn)
        {
            Navigation.NavigateTo("/vendor", replace: true);
        }
    }

    private async Task HandleSignInAsync()
    {
        if (_submitting) return;

        _submitting = true;
        _loginError = null;

        try
        {
            var result = await AuthService.SignInAsync(_form.Email, _form.Password);
            if (!result.Succeeded)
            {
                _loginError = result.ErrorMessage ?? "Sign in failed.";
                return;
            }

            Navigation.NavigateTo("/vendor");
        }
        finally
        {
            _submitting = false;
        }
    }
}
