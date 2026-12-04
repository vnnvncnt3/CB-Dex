namespace Cardbooth.Models;

public sealed record CustomDateHours(
    Guid Id,
    DateOnly Date,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    string? Note = null);

public sealed record EffectiveOperatingHours(
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    bool IsCustom,
    bool IsSunday,
    string? Note = null);

/// <summary>
/// App-wide vendor-configurable settings (holiday deck mode, weekly schedule, and custom date hours).
/// </summary>
public class SiteSettings
{
    public bool ChristmasMode { get; set; } = true;

    public TimeOnly WeekdayOpenTime { get; set; } = BookingRules.OpenTime;
    public TimeOnly WeekdayCloseTime { get; set; } = BookingRules.CloseTime;
    public TimeOnly SundayOpenTime { get; set; } = BookingRules.SundayOpenTime;
    public TimeOnly SundayCloseTime { get; set; } = BookingRules.SundayCloseTime;

    public IReadOnlyList<CustomDateHours> CustomDateHours { get; set; } = [];

    public CustomDateHours? FindCustomHours(DateOnly date) =>
        CustomDateHours.FirstOrDefault(h => h.Date == date);

    public EffectiveOperatingHours GetHoursForDate(DateOnly? date)
    {
        if (date is { } d)
        {
            var custom = FindCustomHours(d);
            if (custom is not null)
            {
                return new EffectiveOperatingHours(
                    custom.OpenTime,
                    custom.CloseTime,
                    IsCustom: true,
                    IsSunday: d.DayOfWeek == DayOfWeek.Sunday,
                    Note: custom.Note);
            }

            if (d.DayOfWeek == DayOfWeek.Sunday)
            {
                return new EffectiveOperatingHours(
                    SundayOpenTime,
                    SundayCloseTime,
                    IsCustom: false,
                    IsSunday: true);
            }
        }

        return new EffectiveOperatingHours(
            WeekdayOpenTime,
            WeekdayCloseTime,
            IsCustom: false,
            IsSunday: false);
    }
}
