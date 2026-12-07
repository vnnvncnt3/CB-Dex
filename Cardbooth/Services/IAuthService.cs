namespace Cardbooth.Services;

public interface IAuthService
{
    bool IsSignedIn { get; }
    string? CurrentVendorEmail { get; }
    event Action? AuthStateChanged;

    Task<ServiceResult> SignInAsync(string email, string password);
    Task<ServiceResult> ChangePasswordAsync(string currentPassword, string newPassword);
    Task SignOutAsync();
}
