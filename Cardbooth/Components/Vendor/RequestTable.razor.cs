using System.Globalization;
using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Components.Vendor;

public partial class RequestTable
{
    private const int PageSize = 10;
    private static readonly BookingStatus?[] FilterOptions = [null, BookingStatus.Pending, BookingStatus.Approved, BookingStatus.Declined];

    private Guid? _processingId;
    private BookingStatus? _statusFilter;
    private int _currentPage = 1;
    private Guid? _lastFocusedRequestId;

    [Inject] private ICardCatalogService CardCatalog { get; set; } = default!;

    [Parameter] public IReadOnlyList<BookingRequest> Requests { get; set; } = [];
    [Parameter] public IReadOnlySet<DateOnly> BlockedDates { get; set; } = new HashSet<DateOnly>();
    [Parameter] public Guid? FocusedRequestId { get; set; }
    [Parameter] public EventCallback<Guid> OnApprove { get; set; }
    [Parameter] public EventCallback<Guid> OnDecline { get; set; }
    [Parameter] public EventCallback<Guid> OnCancel { get; set; }

    private IReadOnlyList<BookingRequest> FilteredRequests =>
        _statusFilter is null
            ? Requests
            : Requests.Where(r => r.Status == _statusFilter).ToList();

    private int TotalPages => Math.Max(1, (int)Math.Ceiling(FilteredRequests.Count / (double)PageSize));

    private IReadOnlyList<BookingRequest> PagedRequests =>
        FilteredRequests
            .Skip((Math.Clamp(_currentPage, 1, TotalPages) - 1) * PageSize)
            .Take(PageSize)
            .ToList();

    protected override void OnParametersSet()
    {
        if (FocusedRequestId != _lastFocusedRequestId)
        {
            _lastFocusedRequestId = FocusedRequestId;
            if (FocusedRequestId is { } targetId)
            {
                _statusFilter = null;
                var index = -1;
                for (var i = 0; i < FilteredRequests.Count; i++)
                {
                    if (FilteredRequests[i].Id == targetId)
                    {
                        index = i;
                        break;
                    }
                }
                _currentPage = index >= 0 ? (index / PageSize) + 1 : 1;
            }
        }

        if (_currentPage > TotalPages)
        {
            _currentPage = TotalPages;
        }
    }

    private static string TableRowClass(bool isFocused) => isFocused
        ? "bg-type-lightning-soft/55 ring-2 ring-inset ring-accent"
        : string.Empty;

    private static string MobileCardClass(bool isFocused) => isFocused
        ? "space-y-3 bg-type-lightning-soft/55 p-4 text-sm ring-2 ring-inset ring-accent"
        : "space-y-3 bg-white p-4 text-sm";

    private bool IsDateBlocked(DateOnly date) => BlockedDates.Contains(date);

    private void SetFilter(BookingStatus? status)
    {
        _statusFilter = status;
        _currentPage = 1;
    }

    private void PreviousPage()
    {
        if (_currentPage > 1) _currentPage--;
    }

    private void NextPage()
    {
        if (_currentPage < TotalPages) _currentPage++;
    }

    // Full Tailwind class strings for each filter button state.
    private string FilterButtonClass(BookingStatus? option) => option == _statusFilter
        ? "rounded-full bg-neutral-950 px-2.5 py-1 text-xs font-bold text-white"
        : "rounded-full border border-neutral-300 bg-neutral-50 px-2.5 py-1 text-xs font-semibold text-neutral-700 transition-colors hover:bg-neutral-100";

    private static string FilterLabel(BookingStatus? status) => status switch
    {
        BookingStatus.Pending => "Pending",
        BookingStatus.Approved => "Approved",
        BookingStatus.Declined => "Declined",
        _ => "All"
    };

    private async Task ApproveAsync(Guid requestId)
    {
        if (_processingId is not null) return;
        _processingId = requestId;
        try { await OnApprove.InvokeAsync(requestId); }
        finally { _processingId = null; }
    }

    private async Task DeclineAsync(Guid requestId)
    {
        if (_processingId is not null) return;
        _processingId = requestId;
        try { await OnDecline.InvokeAsync(requestId); }
        finally { _processingId = null; }
    }

    private async Task CancelAsync(Guid requestId)
    {
        if (_processingId is not null) return;
        _processingId = requestId;
        try { await OnCancel.InvokeAsync(requestId); }
        finally { _processingId = null; }
    }

    private static string FormatSubmitted(DateTime utcTime) =>
        utcTime.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);

    private static string FormatTimeRange(TimeOnly start, TimeOnly end) =>
        $"{start.ToString("h:mm tt", CultureInfo.InvariantCulture)} – {end.ToString("h:mm tt", CultureInfo.InvariantCulture)}";

    private string DesignSwatchClass(string cardDesignId) =>
        CardCatalog.FindByIdSync(cardDesignId)?.SwatchClass ?? "bg-neutral-400";

    private string DesignSwatchStyle(string cardDesignId) =>
        CardCatalog.FindByIdSync(cardDesignId)?.SwatchStyle ?? string.Empty;

    private string DesignName(string cardDesignId) =>
        CardCatalog.GetDisplayNameSync(cardDesignId);
}
