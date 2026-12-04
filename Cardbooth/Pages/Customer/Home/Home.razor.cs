using System.Globalization;
using Cardbooth.Components.Customer;
using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Pages.Customer.Home;

public partial class Home : IDisposable
{
    [Inject] private SiteSettings Settings { get; set; } = default!;
    [Inject] private ISiteSettingsService SiteSettingsService { get; set; } = default!;

    private CalendarGrid? _calendarGrid;
    private DateOnly? _selectedDate = null;
    private string _selectedDesignId = CardDesigns.DefaultId;
    private BookingPreviewState _preview = new(
        CardDesigns.DefaultId,
        null,
        BookingRules.DefaultStartTime,
        BookingRules.DefaultEndTime,
        null);

    private string OperatingHoursBadge
    {
        get
        {
            if (_selectedDate is { } date)
            {
                var h = Settings.GetHoursForDate(date);
                var range = $"{FormatTime(h.OpenTime)} – {FormatTime(h.CloseTime)}";
                if (h.IsCustom) return $"Custom: {range}";
                if (h.IsSunday) return $"Sun: {range}";
                return range;
            }

            return $"Sat {FormatCompact(Settings.WeekdayOpenTime)}–{FormatCompact(Settings.WeekdayCloseTime)} · Sun {FormatCompact(Settings.SundayOpenTime)}–{FormatCompact(Settings.SundayCloseTime)}";
        }
    }

    private string FooterScheduleText =>
        $"Mon–Sat: {FormatTime(Settings.WeekdayOpenTime)} – {FormatTime(Settings.WeekdayCloseTime)} · Sunday: {FormatTime(Settings.SundayOpenTime)} – {FormatTime(Settings.SundayCloseTime)}";

    protected override async Task OnInitializedAsync()
    {
        SiteSettingsService.SettingsChanged += OnSettingsChanged;
        await SiteSettingsService.LoadAsync();
    }

    public void Dispose()
    {
        SiteSettingsService.SettingsChanged -= OnSettingsChanged;
    }

    private void OnSettingsChanged() => _ = InvokeAsync(StateHasChanged);

    private static string FormatTime(TimeOnly time) =>
        time.ToString("h:mm tt", CultureInfo.InvariantCulture);

    private static string FormatCompact(TimeOnly time) =>
        time.Minute == 0
            ? time.ToString("h tt", CultureInfo.InvariantCulture)
            : time.ToString("h:mm tt", CultureInfo.InvariantCulture);

    private void HandleHolidaySelected(string designId)
    {
        _selectedDesignId = designId;
        _preview = _preview with { CardDesignId = designId };
    }

    private void HandlePreviewChanged(BookingPreviewState state)
    {
        _preview = state;
    }

    private async Task HandleBookingSubmittedAsync()
    {
        _selectedDate = null;
        if (_calendarGrid is not null)
        {
            await _calendarGrid.RefreshAsync();
        }
    }

    private async Task HandleDateUnavailableAsync()
    {
        _selectedDate = null;
        if (_calendarGrid is not null)
        {
            await _calendarGrid.RefreshAsync();
        }
    }
}
