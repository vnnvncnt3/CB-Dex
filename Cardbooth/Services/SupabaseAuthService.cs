using Cardbooth.Data;
using Cardbooth.Data.Rows;
using Supabase.Gotrue;
using Supabase.Gotrue.Exceptions;
using Supabase.Gotrue.Interfaces;
using static Supabase.Gotrue.Constants;

namespace Cardbooth.Services;

public class SupabaseAuthService : IAuthService, IDisposable
{
    private readonly Supabase.Client _db;
    private readonly IGotrueClient<User, Session>.AuthEventHandler _handler;

    public event Action? AuthStateChanged;

    public SupabaseAuthService(Supabase.Client db)
    {
        _db = db;
        // Only real sign-in/out changes; token refreshes shouldn't re-render pages.
        _handler = (sender, state) =>
        {
            if (state is AuthState.SignedIn or AuthState.SignedOut)
            {
                AuthStateChanged?.Invoke();
            }
        };
        _db.Auth.AddStateChangedListener(_handler);
    }

    public bool IsSignedIn => _db.Auth.CurrentUser is not null;

    public string? CurrentVendorEmail => _db.Auth.CurrentUser?.Email;

    public async Task<ServiceResult> SignInAsync(string email, string password)
    {
        try
        {
            var session = await _db.Auth.SignIn(email.Trim(), password);
            if (session?.User is null) return ServiceResult.Fail("Invalid email or password.");

            // UX guard only: Row Level Security is what actually protects the data.
            var membership = await _db.From<VendorMemberRow>().Get();
            if (membership.Models.Count == 0)
            {
                await _db.Auth.SignOut(SignOutScope.Local);
                return ServiceResult.Fail("This account is not authorized for vendor access.");
            }

            return ServiceResult.Ok();
        }
        catch (GotrueException)
        {
            return ServiceResult.Fail("Invalid email or password.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("sign-in", ex));
        }
    }

    public async Task<ServiceResult> ChangePasswordAsync(string currentPassword, string newPassword)
    {
        var email = CurrentVendorEmail;
        if (string.IsNullOrWhiteSpace(email))
            return ServiceResult.Fail("Your vendor session has expired. Please sign in again.");

        try
        {
            // Re-verify the current password before updating credentials.
            var verified = await _db.Auth.SignIn(email, currentPassword);
            if (verified?.User is null)
                return ServiceResult.Fail("Current password is incorrect.");
        }
        catch (GotrueException)
        {
            return ServiceResult.Fail("Current password is incorrect.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("verify password", ex));
        }

        try
        {
            var updated = await _db.Auth.Update(new UserAttributes { Password = newPassword });
            if (updated is null)
                return ServiceResult.Fail("Could not update password. Please try again.");

            return ServiceResult.Ok();
        }
        catch (GotrueException ex)
        {
            return ServiceResult.Fail(string.IsNullOrWhiteSpace(ex.Message)
                ? "Could not update password. Choose a stronger password and try again."
                : ex.Message);
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("change password", ex));
        }
    }

    public async Task SignOutAsync()
    {
        try { await _db.Auth.SignOut(SignOutScope.Local); }
        catch (Exception ex) { DbErrors.Handle("sign-out", ex); }
    }

    public void Dispose() => _db.Auth.RemoveStateChangedListener(_handler);
}
