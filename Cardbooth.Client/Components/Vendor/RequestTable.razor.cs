using System.Globalization;
using Cardbooth.Client.Models;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Vendor;

public partial class RequestTable
{
    private static readonly BookingStatus?[] FilterOptions = [null, BookingStatus.Pending, BookingStatus.Approved, BookingStatus.Declined];

    private Guid? _processingId;
    private BookingStatus? _statusFilter;

    [Parameter] public IReadOnlyList<BookingRequest> Requests { get; set; } = [];
    [Parameter] public IReadOnlySet<DateOnly> BlockedDates { get; set; } = new HashSet<DateOnly>();
    [Parameter] public EventCallback<Guid> OnApprove { get; set; }
    [Parameter] public EventCallback<Guid> OnDecline { get; set; }
    [Parameter] public EventCallback<Guid> OnCancel { get; set; }

    private IReadOnlyList<BookingRequest> FilteredRequests =>
        _statusFilter is null
            ? Requests
            : Requests.Where(r => r.Status == _statusFilter).ToList();

    private bool IsDateBlocked(DateOnly date) => BlockedDates.Contains(date);

    private void SetFilter(BookingStatus? status) => _statusFilter = status;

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

    private static string DesignSwatchClass(string cardDesignId) =>
        CardDesigns.FindById(cardDesignId)?.SwatchClass ?? "bg-neutral-400";
}
