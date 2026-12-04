using System.Globalization;
using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Components.Vendor;

public partial class OperatingHoursSettings : IDisposable
{
    private static readonly string[] DayNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

    [Inject] private SiteSettings Settings { get; set; } = default!;
    [Inject] private ISiteSettingsService SiteSettingsService { get; set; } = default!;

    private TimeOnly _weekdayOpen;
    private TimeOnly _weekdayClose;
    private TimeOnly _sundayOpen;
    private TimeOnly _sundayClose;

    private DateOnly _today;
    private DateOnly _firstMonth;
    private DateOnly _visibleMonth;
    private DateOnly? _selectedDate;
    private TimeOnly _customOpen = BookingRules.OpenTime;
    private TimeOnly _customClose = BookingRules.CloseTime;
    private string _customNote = string.Empty;

    private bool _savingWeekly;
    private string? _weeklyError;
    private string? _weeklySuccess;

    private bool _savingCustom;
    private string? _customError;
    private string? _customSuccess;

    private int LeadingBlanks => (int)_visibleMonth.DayOfWeek;
    private int DaysInMonth => DateTime.DaysInMonth(_visibleMonth.Year, _visibleMonth.Month);
    private bool CanGoPrevious => _visibleMonth > _firstMonth;

    private IReadOnlyList<CustomDateHours> UpcomingCustomHours =>
        Settings.CustomDateHours.Where(h => h.Date >= _today).OrderBy(h => h.Date).ToList();

    protected override void OnInitialized()
    {
        _today = DateOnly.FromDateTime(DateTime.Today);
        _firstMonth = new DateOnly(_today.Year, _today.Month, 1);
        _visibleMonth = _firstMonth;
        SyncWeeklyFromSettings();
        SiteSettingsService.SettingsChanged += OnSettingsChanged;
    }

    public void Dispose()
    {
        SiteSettingsService.SettingsChanged -= OnSettingsChanged;
    }

    private void OnSettingsChanged() =>
        _ = InvokeAsync(() =>
        {
            SyncWeeklyFromSettings();
            StateHasChanged();
        });

    private void SyncWeeklyFromSettings()
    {
        _weekdayOpen = Settings.WeekdayOpenTime;
        _weekdayClose = Settings.WeekdayCloseTime;
        _sundayOpen = Settings.SundayOpenTime;
        _sundayClose = Settings.SundayCloseTime;
    }

    private void ResetWeeklyDefaults()
    {
        _weekdayOpen = BookingRules.OpenTime;
        _weekdayClose = BookingRules.CloseTime;
        _sundayOpen = BookingRules.SundayOpenTime;
        _sundayClose = BookingRules.SundayCloseTime;
        _weeklyError = null;
        _weeklySuccess = null;
    }

    private async Task SaveWeeklyHoursAsync()
    {
        if (_savingWeekly) return;
        _savingWeekly = true;
        _weeklyError = null;
        _weeklySuccess = null;

        try
        {
            var result = await SiteSettingsService.SetOperatingHoursAsync(
                _weekdayOpen, _weekdayClose, _sundayOpen, _sundayClose);
            if (!result.Succeeded)
            {
                _weeklyError = result.ErrorMessage ?? "Could not save weekly hours.";
                return;
            }

            _weeklySuccess = "Weekly operating hours saved and updated for customers.";
        }
        finally
        {
            _savingWeekly = false;
        }
    }

    private void PreviousMonth()
    {
        if (CanGoPrevious) _visibleMonth = _visibleMonth.AddMonths(-1);
    }

    private void NextMonth()
    {
        _visibleMonth = _visibleMonth.AddMonths(1);
    }

    private void SelectDate(DateOnly date)
    {
        if (date < _today) return;
        _selectedDate = date;
        _visibleMonth = new DateOnly(date.Year, date.Month, 1);
        _customError = null;
        _customSuccess = null;

        var existing = Settings.FindCustomHours(date);
        if (existing is not null)
        {
            _customOpen = existing.OpenTime;
            _customClose = existing.CloseTime;
            _customNote = existing.Note ?? string.Empty;
        }
        else
        {
            var effective = Settings.GetHoursForDate(date);
            _customOpen = effective.OpenTime;
            _customClose = effective.CloseTime;
            _customNote = string.Empty;
        }
    }

    private async Task SaveCustomDateHoursAsync()
    {
        if (_savingCustom || _selectedDate is not { } date) return;
        _savingCustom = true;
        _customError = null;
        _customSuccess = null;

        try
        {
            var result = await SiteSettingsService.UpsertCustomDateHoursAsync(
                date, _customOpen, _customClose, _customNote);
            if (!result.Succeeded)
            {
                _customError = result.ErrorMessage ?? "Could not save custom date hours.";
                return;
            }

            _customSuccess = $"Saved custom hours for {date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}.";
        }
        finally
        {
            _savingCustom = false;
        }
    }

    private async Task DeleteCustomDateHoursAsync(Guid id)
    {
        _customError = null;
        _customSuccess = null;

        var result = await SiteSettingsService.DeleteCustomDateHoursAsync(id);
        if (!result.Succeeded)
        {
            _customError = result.ErrorMessage ?? "Could not remove custom date hours.";
            return;
        }

        _customSuccess = "Custom date hours removed.";
    }

    private static string GetDayClass(DateOnly date, bool isPast, bool isSelected)
    {
        if (isPast) return "cursor-not-allowed text-neutral-300";
        if (isSelected) return "bg-accent font-bold text-neutral-950 ring-2 ring-neutral-950";
        return "bg-white text-neutral-950 hover:bg-type-lightning-soft";
    }

    private void OnWeekdayOpenChanged(ChangeEventArgs args)
    {
        if (TryParseTime(args.Value?.ToString(), out var t)) _weekdayOpen = t;
    }

    private void OnWeekdayCloseChanged(ChangeEventArgs args)
    {
        if (TryParseTime(args.Value?.ToString(), out var t)) _weekdayClose = t;
    }

    private void OnSundayOpenChanged(ChangeEventArgs args)
    {
        if (TryParseTime(args.Value?.ToString(), out var t)) _sundayOpen = t;
    }

    private void OnSundayCloseChanged(ChangeEventArgs args)
    {
        if (TryParseTime(args.Value?.ToString(), out var t)) _sundayClose = t;
    }

    private void OnCustomOpenChanged(ChangeEventArgs args)
    {
        if (TryParseTime(args.Value?.ToString(), out var t)) _customOpen = t;
    }

    private void OnCustomCloseChanged(ChangeEventArgs args)
    {
        if (TryParseTime(args.Value?.ToString(), out var t)) _customClose = t;
    }

    private static bool TryParseTime(string? raw, out TimeOnly time)
    {
        if (!string.IsNullOrWhiteSpace(raw)
            && TimeOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out time))
        {
            return true;
        }
        time = default;
        return false;
    }

    private static string FormatInput(TimeOnly time) =>
        time.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static string FormatDisplay(TimeOnly time) =>
        time.ToString("h:mm tt", CultureInfo.InvariantCulture);
}
