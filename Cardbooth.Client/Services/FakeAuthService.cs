namespace Cardbooth.Client.Services;

// TODO: Replace FakeAuthService with Supabase Auth during database integration.
// This in-memory placeholder is only for building and previewing Vendor screens in Tier 1; it provides no real security.
public class FakeAuthService : IAuthService
{
    public const string DemoEmail = "vendor@cardbooth.local";
    public const string DemoPassword = "cardbooth-demo";

    private readonly FakeCardboothStore _store;

    public FakeAuthService(FakeCardboothStore store)
    {
        _store = store;
    }

    public bool IsSignedIn => _store.IsVendorSignedIn;
    public string? CurrentVendorEmail => _store.SignedInVendorEmail;

    public event Action? AuthStateChanged;

    public Task<ServiceResult> SignInAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return Task.FromResult(ServiceResult.Fail("Please enter both email and password."));
        }

        if (!string.Equals(email.Trim(), DemoEmail, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(password, DemoPassword, StringComparison.Ordinal))
        {
            return Task.FromResult(ServiceResult.Fail("Invalid demo vendor credentials."));
        }

        _store.IsVendorSignedIn = true;
        _store.SignedInVendorEmail = email.Trim();
        AuthStateChanged?.Invoke();
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task SignOutAsync()
    {
        _store.IsVendorSignedIn = false;
        _store.SignedInVendorEmail = null;
        AuthStateChanged?.Invoke();
        return Task.CompletedTask;
    }
}
