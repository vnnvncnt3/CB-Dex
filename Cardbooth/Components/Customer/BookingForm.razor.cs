using System.Globalization;
using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Cardbooth.Components.Customer;

public sealed record BookingPreviewState(
    string CardDesignId,
    string? Organization,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Venue);

public partial class BookingForm : IDisposable
{
    private IReadOnlyList<CardDesignOption> _activeDesigns = CardDesigns.All;
    private IReadOnlyList<CardCategoryOption> _categories = CardDesigns.DefaultCategories;
    private BookingRequestFormModel _form = new();
    private EditContext _editContext = default!;
    private BookingRequest? _confirmedRequest;
    private string? _submitError;
    private bool _submitting;
    private bool _copiedReference;
    private bool _scrollToReceiptPending;
    private DateOnly? _lastSyncedDate;
    private string _lastSyncedDesignId = CardDesigns.DefaultId;

    [Inject] private IAvailabilityService Availability { get; set; } = default!;
    [Inject] private IBookingService BookingService { get; set; } = default!;
    [Inject] private ICardCatalogService CardCatalog { get; set; } = default!;
    [Inject] private SiteSettings Settings { get; set; } = default!;
    [Inject] private ISiteSettingsService SiteSettingsService { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public DateOnly? SelectedDate { get; set; }
    [Parameter] public string SelectedDesignId { get; set; } = CardDesigns.DefaultId;
    [Parameter] public EventCallback<string> SelectedDesignIdChanged { get; set; }
    [Parameter] public EventCallback<BookingPreviewState> OnPreviewChanged { get; set; }
    [Parameter] public EventCallback OnSubmitted { get; set; }
    [Parameter] public EventCallback OnDateUnavailable { get; set; }
    [Parameter] public bool ShowHolidayDesigns { get; set; } = true;

    private IEnumerable<CardCategoryOption> Categories =>
        ShowHolidayDesigns ? _categories : _categories.Where(c => !c.IsHolidayGated);

    private EffectiveOperatingHours ActiveHours => Settings.GetHoursForDate(_form.EventDate);

    private string FormattedSelectedDate =>
        _form.EventDate is { } date
            ? date.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture)
            : string.Empty;

    private string OpenTimeValue => ActiveHours.OpenTime.ToString("HH:mm", CultureInfo.InvariantCulture);
    private string CloseTimeValue => ActiveHours.CloseTime.ToString("HH:mm", CultureInfo.InvariantCulture);

    private string OperatingHoursNotice
    {
        get
        {
            var h = ActiveHours;
            var openText = h.OpenTime.ToString("h:mm tt", CultureInfo.InvariantCulture);
            var closeText = h.CloseTime.ToString("h:mm tt", CultureInfo.InvariantCulture);
            if (h.IsCustom)
                return $"Custom hours for selected date: {openText} – {closeText}";
            if (h.IsSunday)
                return $"Sunday operating hours: {openText} – {closeText}";

            var sunClose = Settings.SundayCloseTime.ToString("h:mm tt", CultureInfo.InvariantCulture);
            return $"Operating hours: {openText} – {closeText} (Sundays close at {sunClose})";
        }
    }

    private string StartTimeValue =>
        _form.StartTime is { } time
            ? time.ToString("HH:mm", CultureInfo.InvariantCulture)
            : string.Empty;

    private string EndTimeValue =>
        _form.EndTime is { } time
            ? time.ToString("HH:mm", CultureInfo.InvariantCulture)
            : string.Empty;

    private CardDesignOption ActiveDesign =>
        _activeDesigns.FirstOrDefault(d => string.Equals(d.Id, _form.CardDesign, StringComparison.OrdinalIgnoreCase))
        ?? CardCatalog.FindByIdSync(_form.CardDesign)
        ?? _activeDesigns.FirstOrDefault()
        ?? CardDesigns.All[0];

    private string ReadOnlyDateClass => HasValidationError(nameof(BookingRequestFormModel.EventDate))
        ? "mt-1 w-full rounded-lg border border-holiday-red bg-neutral-100 px-3 py-2 text-sm font-semibold text-neutral-950 placeholder:font-normal placeholder:text-neutral-500"
        : "mt-1 w-full rounded-lg border border-neutral-300 bg-neutral-100 px-3 py-2 text-sm font-semibold text-neutral-950 placeholder:font-normal placeholder:text-neutral-500";

    private string StartTimeInputClass => HasValidationError(nameof(BookingRequestFormModel.StartTime))
        ? "field-input invalid"
        : "field-input";

    private string EndTimeInputClass => HasValidationError(nameof(BookingRequestFormModel.EndTime))
        ? "field-input invalid"
        : "field-input";

    protected override async Task OnInitializedAsync()
    {
        InitializeForm(SelectedDate, SelectedDesignId);
        CardCatalog.CatalogChanged += OnCatalogChanged;
        SiteSettingsService.SettingsChanged += OnSettingsChanged;
        _categories = await CardCatalog.GetCategoriesAsync();
        _activeDesigns = await CardCatalog.GetAllAsync(includeInactive: false);
        SyncOperatingHoursBounds(adjustOutOfBounds: true);
    }

    public void Dispose()
    {
        CardCatalog.CatalogChanged -= OnCatalogChanged;
        SiteSettingsService.SettingsChanged -= OnSettingsChanged;
    }

    private void OnSettingsChanged() =>
        _ = InvokeAsync(() =>
        {
            SyncOperatingHoursBounds(adjustOutOfBounds: true);
            StateHasChanged();
        });

    private void OnCatalogChanged() =>
        _ = InvokeAsync(async () =>
        {
            _categories = await CardCatalog.GetCategoriesAsync();
            _activeDesigns = await CardCatalog.GetAllAsync(includeInactive: false);
            StateHasChanged();
        });

    protected override void OnParametersSet()
    {
        if (SelectedDate != _lastSyncedDate)
        {
            _lastSyncedDate = SelectedDate;
            _form.EventDate = SelectedDate;
            _submitError = null;
            if (SelectedDate is not null)
            {
                _confirmedRequest = null;
                _copiedReference = false;
            }
            SyncOperatingHoursBounds(adjustOutOfBounds: true);
            _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.EventDate));
        }

        if (!string.Equals(SelectedDesignId, _lastSyncedDesignId, StringComparison.OrdinalIgnoreCase))
        {
            _lastSyncedDesignId = SelectedDesignId;
            _form.CardDesign = SelectedDesignId;
            _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.CardDesign));
        }
    }

    private void InitializeForm(DateOnly? selectedDate, string designId)
    {
        _form = new BookingRequestFormModel
        {
            EventDate = selectedDate,
            CardDesign = designId
        };
        _lastSyncedDate = selectedDate;
        _lastSyncedDesignId = designId;
        _editContext = new EditContext(_form);
        SyncOperatingHoursBounds(adjustOutOfBounds: true);
    }

    private void SyncOperatingHoursBounds(bool adjustOutOfBounds)
    {
        var hours = ActiveHours;
        _form.AllowedOpenTime = hours.OpenTime;
        _form.AllowedCloseTime = hours.CloseTime;

        if (!adjustOutOfBounds) return;

        var changed = false;
        if (_form.StartTime is { } start && start < hours.OpenTime)
        {
            _form.StartTime = hours.OpenTime;
            changed = true;
        }
        if (_form.EndTime is { } end && end > hours.CloseTime)
        {
            _form.EndTime = hours.CloseTime;
            changed = true;
        }
        if (_form.StartTime is { } s && _form.EndTime is { } e && e <= s)
        {
            _form.StartTime = hours.OpenTime;
            _form.EndTime = hours.CloseTime;
            changed = true;
        }
        if (changed)
        {
            _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.StartTime));
            _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.EndTime));
            _ = NotifyDetailsChangedAsync();
        }
    }

    private bool HasValidationError(string fieldName) =>
        _editContext.GetValidationMessages(new FieldIdentifier(_form, fieldName)).Any();

    private IEnumerable<CardDesignOption> GetDesignsByCategory(string categoryId) =>
        _activeDesigns.Where(d => string.Equals(d.Category, categoryId, StringComparison.OrdinalIgnoreCase));

    private bool IsDesignSelected(string designId) =>
        string.Equals(_form.CardDesign, designId, StringComparison.OrdinalIgnoreCase);

    // Complete Tailwind class strings so Tailwind 3.4.17 generates both states.
    private static string DesignButtonClass(bool isSelected) => isSelected
        ? "flex flex-col items-center rounded-xl border-2 border-neutral-950 bg-accent/20 p-2 text-center shadow-sm ring-2 ring-accent transition-colors"
        : "flex flex-col items-center rounded-xl border border-neutral-300 bg-white p-2 text-center transition-colors hover:border-neutral-400 hover:bg-neutral-50";

    private async Task SelectVenueAsync(string venue)
    {
        _form.Venue = venue;
        _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.Venue));
        await NotifyDetailsChangedAsync();
    }

    private async Task SelectCardDesignAsync(string designId)
    {
        _form.CardDesign = designId;
        _lastSyncedDesignId = designId;
        _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.CardDesign));
        await SelectedDesignIdChanged.InvokeAsync(designId);
        await NotifyDetailsChangedAsync();
    }

    private async Task OnStartTimeChangedAsync(ChangeEventArgs args)
    {
        _form.StartTime = ParseTimeInput(args.Value?.ToString());
        _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.StartTime));
        await NotifyDetailsChangedAsync();
    }

    private async Task OnEndTimeChangedAsync(ChangeEventArgs args)
    {
        _form.EndTime = ParseTimeInput(args.Value?.ToString());
        _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.EndTime));
        await NotifyDetailsChangedAsync();
    }

    private Task NotifyDetailsChangedAsync() =>
        OnPreviewChanged.InvokeAsync(new BookingPreviewState(
            _form.CardDesign,
            _form.Organization,
            _form.StartTime,
            _form.EndTime,
            _form.Venue));

    private static TimeOnly? ParseTimeInput(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (TimeOnly.TryParseExact(raw, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
            return exact;
        return TimeOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }

    private async Task HandleValidSubmitAsync()
    {
        if (_submitting || _form.EventDate is not { } date) return;

        _submitting = true;
        _submitError = null;
        _confirmedRequest = null;

        try
        {
            var selectedCard = await CardCatalog.GetByIdAsync(_form.CardDesign);
            var isHolidayGated = selectedCard is not null &&
                (_categories.FirstOrDefault(c => string.Equals(c.Id, selectedCard.Category, StringComparison.OrdinalIgnoreCase))?.IsHolidayGated
                 ?? string.Equals(selectedCard.Category, CardDesignCategory.HolidaySpecial, StringComparison.OrdinalIgnoreCase));
            if (selectedCard is null || !selectedCard.IsActive || (!ShowHolidayDesigns && isHolidayGated))
            {
                _submitError = "The selected card design is no longer available. Please choose another template.";
                return;
            }

            if (!await Availability.IsDateAvailableAsync(date))
            {
                _submitError = "This date was just blocked or booked. Please choose another open date.";
                await OnDateUnavailable.InvokeAsync();
                return;
            }

            var request = _form.ToBookingRequest();
            var result = await BookingService.SubmitAsync(request);

            if (!result.Succeeded || result.CreatedRequest is null)
            {
                _submitError = result.ErrorMessage ?? "Could not submit your booking request. Please try again.";
                await OnDateUnavailable.InvokeAsync();
                return;
            }

            var created = result.CreatedRequest;
            await OnSubmitted.InvokeAsync();
            var fallbackId = _activeDesigns.FirstOrDefault(d =>
                ShowHolidayDesigns || !(_categories.FirstOrDefault(c => string.Equals(c.Id, d.Category, StringComparison.OrdinalIgnoreCase))?.IsHolidayGated
                    ?? string.Equals(d.Category, CardDesignCategory.HolidaySpecial, StringComparison.OrdinalIgnoreCase)))?.Id
                ?? CardDesigns.DefaultId;
            InitializeForm(null, fallbackId);
            await SelectedDesignIdChanged.InvokeAsync(fallbackId);
            await NotifyDetailsChangedAsync();
            _confirmedRequest = created;
            _copiedReference = false;
            _scrollToReceiptPending = true;
        }
        finally
        {
            _submitting = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_scrollToReceiptPending)
        {
            _scrollToReceiptPending = false;
            await JS.InvokeVoidAsync("cbdexScrollToElement", "booking-receipt-banner");
        }
    }

    private async Task CopyReferenceAsync(string referenceCode)
    {
        if (await JS.InvokeAsync<bool>("cbdexCopyText", referenceCode))
        {
            _copiedReference = true;
        }
    }
}
