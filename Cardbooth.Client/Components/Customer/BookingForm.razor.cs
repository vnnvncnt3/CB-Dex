using System.Globalization;
using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Cardbooth.Client.Components.Customer;

public sealed record BookingPreviewState(
    string CardDesignId,
    string? Organization,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Venue);

public partial class BookingForm
{
    private static readonly CardDesignCategory[] AllCategories =
    [
        CardDesignCategory.Standard,
        CardDesignCategory.HolidaySpecial,
        CardDesignCategory.PokemonType
    ];

    private static readonly CardDesignCategory[] NonHolidayCategories =
    [
        CardDesignCategory.Standard,
        CardDesignCategory.PokemonType
    ];

    private BookingRequestFormModel _form = new();
    private EditContext _editContext = default!;
    private BookingRequest? _confirmedRequest;
    private string? _submitError;
    private bool _submitting;
    private DateOnly? _lastSyncedDate;
    private string _lastSyncedDesignId = CardDesigns.DefaultId;

    [Inject] private IAvailabilityService Availability { get; set; } = default!;
    [Inject] private IBookingService BookingService { get; set; } = default!;

    [Parameter] public DateOnly? SelectedDate { get; set; }
    [Parameter] public string SelectedDesignId { get; set; } = CardDesigns.DefaultId;
    [Parameter] public EventCallback<string> SelectedDesignIdChanged { get; set; }
    [Parameter] public EventCallback<BookingPreviewState> OnPreviewChanged { get; set; }
    [Parameter] public EventCallback OnSubmitted { get; set; }
    [Parameter] public EventCallback OnDateUnavailable { get; set; }
    [Parameter] public bool ShowHolidayDesigns { get; set; } = true;

    private CardDesignCategory[] Categories => ShowHolidayDesigns ? AllCategories : NonHolidayCategories;

    private string FormattedSelectedDate =>
        _form.EventDate is { } date
            ? date.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture)
            : string.Empty;

    private string OpenTimeValue => BookingRules.OpenTime.ToString("HH:mm", CultureInfo.InvariantCulture);
    private string CloseTimeValue => BookingRules.CloseTime.ToString("HH:mm", CultureInfo.InvariantCulture);

    private string StartTimeValue =>
        _form.StartTime is { } time
            ? time.ToString("HH:mm", CultureInfo.InvariantCulture)
            : string.Empty;

    private string EndTimeValue =>
        _form.EndTime is { } time
            ? time.ToString("HH:mm", CultureInfo.InvariantCulture)
            : string.Empty;

    private CardDesignOption ActiveDesign =>
        CardDesigns.FindById(_form.CardDesign) ?? CardDesigns.All[0];

    private string ReadOnlyDateClass => HasValidationError(nameof(BookingRequestFormModel.EventDate))
        ? "mt-1 w-full rounded-lg border border-holiday-red bg-neutral-100 px-3 py-2 text-sm font-semibold text-neutral-950 placeholder:font-normal placeholder:text-neutral-500"
        : "mt-1 w-full rounded-lg border border-neutral-300 bg-neutral-100 px-3 py-2 text-sm font-semibold text-neutral-950 placeholder:font-normal placeholder:text-neutral-500";

    private string StartTimeInputClass => HasValidationError(nameof(BookingRequestFormModel.StartTime))
        ? "field-input invalid"
        : "field-input";

    private string EndTimeInputClass => HasValidationError(nameof(BookingRequestFormModel.EndTime))
        ? "field-input invalid"
        : "field-input";

    protected override void OnInitialized()
    {
        InitializeForm(SelectedDate, SelectedDesignId);
    }

    protected override void OnParametersSet()
    {
        if (SelectedDate != _lastSyncedDate)
        {
            _lastSyncedDate = SelectedDate;
            _form.EventDate = SelectedDate;
            _submitError = null;
            _confirmedRequest = null;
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
    }

    private bool HasValidationError(string fieldName) =>
        _editContext.GetValidationMessages(new FieldIdentifier(_form, fieldName)).Any();

    private static IEnumerable<CardDesignOption> GetDesignsByCategory(CardDesignCategory category) =>
        CardDesigns.All.Where(d => d.Category == category);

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

            _confirmedRequest = result.CreatedRequest;
            InitializeForm(null, CardDesigns.DefaultId);
            await SelectedDesignIdChanged.InvokeAsync(CardDesigns.DefaultId);
            await NotifyDetailsChangedAsync();
            await OnSubmitted.InvokeAsync();
        }
        finally
        {
            _submitting = false;
        }
    }
}
