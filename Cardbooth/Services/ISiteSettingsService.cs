namespace Cardbooth.Services;

public interface ISiteSettingsService
{
    Task LoadAsync();
    Task<ServiceResult> SetChristmasModeAsync(bool enabled);
}