using Cardbooth.Models;

namespace Cardbooth.Services;

public interface ISiteSettingsService
{
    event Action? SettingsChanged;
    Task LoadAsync();
    Task<ServiceResult> SetChristmasModeAsync(bool enabled);
    Task<ServiceResult> SetOperatingHoursAsync(
        TimeOnly weekdayOpen,
        TimeOnly weekdayClose,
        TimeOnly sundayOpen,
        TimeOnly sundayClose);
    Task<ServiceResult> UpsertCustomDateHoursAsync(
        DateOnly date,
        TimeOnly openTime,
        TimeOnly closeTime,
        string? note);
    Task<ServiceResult> DeleteCustomDateHoursAsync(Guid id);
}
