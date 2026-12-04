using System.Globalization;
using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Components.Customer;

public partial class CalendarGrid : IDisposable
{
    private static readonly string[] DayNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

    private enum DayState { Open, Selected, Unavailable, Past }

    private DateOnly _firstMonth;
    private DateOnly _visibleMonth;
    private DateOnly _earliestBookable;
    private IReadOnlySet<DateOnly> _unavailable = new HashSet<DateOnly>();
    private bool _loading;

    [Inject] private IAvailabilityService Availability { get; set; } = default!;
    [Inject] private SiteSettings Settings { get; set; } = default!;
    [Inject] private ISiteSettingsService SiteSettingsService { get; set; } = default!;

    [Parameter] public DateOnly? SelectedDate { get; set; }
    [Parameter] public EventCallback<DateOnly?> SelectedDateChanged { get; set; }

    private int LeadingBlanks => (int)_visibleMonth.DayOfWeek;
    private int DaysInMonth => DateTime.DaysInMonth(_visibleMonth.Year, _visibleMonth.Month);
    private bool CanGoPrevious => _visibleMonth > _firstMonth;

    private bool MonthHasCustomHours =>
        Settings.CustomDateHours.Any(h =>
            h.Date.Year == _visibleMonth.Year
            && h.Date.Month == _visibleMonth.Month
            && GetState(h.Date) is DayState.Open or DayState.Selected);

    protected override async Task OnInitializedAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        _firstMonth = new DateOnly(today.Year, today.Month, 1);
        _visibleMonth = _firstMonth;
        _earliestBookable = today.AddDays(BookingRules.MinNoticeDays);
        SiteSettingsService.SettingsChanged += OnSettingsChanged;

        await LoadMonthAsync();
    }

    public void Dispose()
    {
        SiteSettingsService.SettingsChanged -= OnSettingsChanged;
    }

    private void OnSettingsChanged() => _ = InvokeAsync(StateHasChanged);

    public async Task RefreshAsync()
    {
        await LoadMonthAsync();
        StateHasChanged();
    }

    private async Task LoadMonthAsync()
    {
        _loading = true;
        _unavailable = await Availability.GetUnavailableDatesAsync(_visibleMonth.Year, _visibleMonth.Month);
        _loading = false;
    }

    private Task PreviousMonthAsync() => ChangeMonthAsync(-1);

    private Task NextMonthAsync() => ChangeMonthAsync(1);

    private async Task ChangeMonthAsync(int delta)
    {
        _visibleMonth = _visibleMonth.AddMonths(delta);
        await LoadMonthAsync();
    }

    private async Task SelectAsync(DateOnly date)
    {
        SelectedDate = date;
        await SelectedDateChanged.InvokeAsync(date);
    }

    private DayState GetState(DateOnly date)
    {
        if (date < _earliestBookable) return DayState.Past;
        if (_unavailable.Contains(date)) return DayState.Unavailable;
        return date == SelectedDate ? DayState.Selected : DayState.Open;
    }

    private bool HasCustomHours(DateOnly date) => Settings.FindCustomHours(date) is not null;

    // Full class strings on purpose: Tailwind only generates classes it can read as whole words.
    private static string DayClass(DayState state) => state switch
    {
        DayState.Selected => "bg-accent font-bold text-neutral-950 ring-2 ring-neutral-950",
        DayState.Open => "bg-white text-neutral-950 hover:bg-type-lightning-soft",
        DayState.Unavailable => "cursor-not-allowed bg-neutral-200 text-neutral-400 line-through",
        _ => "cursor-not-allowed text-neutral-300"
    };

    private string? Tooltip(DateOnly date, DayState state)
    {
        if (state is DayState.Unavailable or DayState.Past) return null;
        var h = Settings.GetHoursForDate(date);
        var range = $"{h.OpenTime.ToString("h:mm tt", CultureInfo.InvariantCulture)} – {h.CloseTime.ToString("h:mm tt", CultureInfo.InvariantCulture)}";
        if (h.IsCustom)
        {
            return string.IsNullOrWhiteSpace(h.Note)
                ? $"Custom hours: {range}"
                : $"Custom hours: {range} ({h.Note})";
        }
        return h.IsSunday ? $"Sunday hours: {range}" : $"Operating hours: {range}";
    }

    private string Label(DateOnly date, DayState state)
    {
        var text = date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        if (state is DayState.Unavailable) return $"{text}, unavailable";
        if (state is DayState.Past) return $"{text}, not available";

        var h = Settings.GetHoursForDate(date);
        var hoursSuffix = $"{h.OpenTime.ToString("h:mm tt", CultureInfo.InvariantCulture)} to {h.CloseTime.ToString("h:mm tt", CultureInfo.InvariantCulture)}";
        return state == DayState.Selected
            ? $"{text}, selected, {hoursSuffix}"
            : $"{text}, available, {hoursSuffix}";
    }
}
