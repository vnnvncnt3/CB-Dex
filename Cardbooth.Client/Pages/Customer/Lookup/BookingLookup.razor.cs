using System.Globalization;
using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cardbooth.Client.Pages.Customer.Lookup;

public partial class BookingLookup
{
    private string _searchQuery = string.Empty;
    private string? _lastRouteCode;
    private bool _searching;
    private bool _hasSearched;
    private bool _copied;
    private string? _searchError;
    private IReadOnlyList<BookingRequest> _matches = [];
    private BookingRequest? _selectedBooking;

    [Inject] private IBookingService BookingService { get; set; } = default!;
    [Inject] private ICardCatalogService CardCatalog { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public string? ReferenceCode { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        if (!string.Equals(ReferenceCode, _lastRouteCode, StringComparison.OrdinalIgnoreCase))
        {
            _lastRouteCode = ReferenceCode;
            if (!string.IsNullOrWhiteSpace(ReferenceCode))
            {
                _searchQuery = ReferenceCode.Trim();
                await ExecuteSearchAsync(_searchQuery);
            }
        }
    }

    private Task HandleSearchAsync() => ExecuteSearchAsync(_searchQuery);

    private Task QuickLookupAsync(string code)
    {
        _searchQuery = code;
        return ExecuteSearchAsync(code);
    }

    private async Task ExecuteSearchAsync(string rawQuery)
    {
        _copied = false;
        _searchError = null;

        if (string.IsNullOrWhiteSpace(rawQuery))
        {
            _searchError = "Please enter a booking reference code (e.g., CB-111101) or mobile number.";
            _hasSearched = false;
            _matches = [];
            _selectedBooking = null;
            return;
        }

        _searching = true;
        try
        {
            _matches = await BookingService.LookupAsync(rawQuery);
            _hasSearched = true;
            _selectedBooking = _matches.FirstOrDefault();
        }
        finally
        {
            _searching = false;
        }
    }

    private void SelectBooking(BookingRequest booking)
    {
        _selectedBooking = booking;
        _copied = false;
    }

    private CardDesignOption ResolveDesign(string designId) =>
        CardCatalog.FindByIdSync(designId) ?? CardDesigns.All[0];

    private async Task CopyReferenceAsync(string referenceCode)
    {
        var ok = await JS.InvokeAsync<bool>("cbdexCopyText", referenceCode);
        if (ok)
        {
            _copied = true;
        }
    }

    private Task PrintTicketAsync() => JS.InvokeVoidAsync("window.print").AsTask();

    private static string BuildQrPayload(BookingRequest booking) =>
        $"CBDEX|{booking.DisplayReferenceCode}|{booking.EventDate:yyyy-MM-dd}|{booking.Status.ToString().ToUpperInvariant()}";

    private static string FormatTimeRange(TimeOnly start, TimeOnly end) =>
        $"{start.ToString("h:mm tt", CultureInfo.InvariantCulture)} – {end.ToString("h:mm tt", CultureInfo.InvariantCulture)}";

    private static string MatchCardClass(bool isCurrent) => isCurrent
        ? "rounded-xl border-2 border-neutral-950 bg-accent/20 p-3 text-left ring-2 ring-accent"
        : "rounded-xl border border-neutral-300 bg-white p-3 text-left transition-colors hover:bg-neutral-50";

    // Full Tailwind class strings so Tailwind 3.4.17 scans every status banner.
    private static string StatusBannerClass(BookingStatus status) => status switch
    {
        BookingStatus.Approved => "rounded-2xl border-2 border-holiday-green bg-type-grass-soft p-5 text-neutral-950",
        BookingStatus.Pending => "rounded-2xl border-2 border-accent bg-type-lightning-soft p-5 text-neutral-950",
        _ => "rounded-2xl border-2 border-holiday-red bg-type-fire-soft p-5 text-neutral-950"
    };

    private static string StatusHeadline(BookingStatus status) => status switch
    {
        BookingStatus.Approved => "Booking Confirmed — Pass Ready!",
        BookingStatus.Pending => "Awaiting Vendor Review",
        _ => "Request Declined"
    };

    private static string StatusDescription(BookingStatus status) => status switch
    {
        BookingStatus.Approved => "Present this CB-Dex QR ticket at your event booth setup for quick verification.",
        BookingStatus.Pending => "Your request is in the vendor queue. Refresh or check back with your reference code once reviewed.",
        _ => "This reservation is no longer active. You can submit another available date on the calendar."
    };

    private static string StepThreeClass(BookingStatus status) => status switch
    {
        BookingStatus.Approved => "rounded-lg bg-holiday-green px-3 py-2 text-white",
        BookingStatus.Declined => "rounded-lg bg-holiday-red px-3 py-2 text-white",
        _ => "rounded-lg bg-white/60 px-3 py-2 text-neutral-500"
    };

    private static string StepThreeLabel(BookingStatus status) => status switch
    {
        BookingStatus.Approved => "✓ Pass Active",
        BookingStatus.Declined => "✕ Declined",
        _ => "○ Pass Pending"
    };

    private static string QrStatusTextClass(BookingStatus status) => status switch
    {
        BookingStatus.Approved => "text-holiday-green",
        BookingStatus.Pending => "text-amber-700",
        _ => "text-holiday-red"
    };

    private static string QrStatusCaption(BookingStatus status) => status switch
    {
        BookingStatus.Approved => "Active Event Pass · Valid at Booth",
        BookingStatus.Pending => "Provisional QR · Pending Approval",
        _ => "Inactive QR · Request Declined"
    };
}
