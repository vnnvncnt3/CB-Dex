using System.Globalization;
using Cardbooth.Client.Models;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Vendor;

public partial class RequestTable
{
    private Guid? _processingId;

    [Parameter] public IReadOnlyList<BookingRequest> Requests { get; set; } = [];
    [Parameter] public IReadOnlySet<DateOnly> BlockedDates { get; set; } = new HashSet<DateOnly>();
    [Parameter] public EventCallback<Guid> OnApprove { get; set; }
    [Parameter] public EventCallback<Guid> OnDecline { get; set; }

    private bool IsDateBlocked(DateOnly date) => BlockedDates.Contains(date);

    private async Task ApproveAsync(Guid requestId)
    {
        if (_processingId is not null) return;
        _processingId = requestId;
        try
        {
            await OnApprove.InvokeAsync(requestId);
        }
        finally
        {
            _processingId = null;
        }
    }

    private async Task DeclineAsync(Guid requestId)
    {
        if (_processingId is not null) return;
        _processingId = requestId;
        try
        {
            await OnDecline.InvokeAsync(requestId);
        }
        finally
        {
            _processingId = null;
        }
    }

    private static string FormatSubmitted(DateTime utcTime) =>
        utcTime.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);

    private static string FormatTimeRange(TimeOnly start, TimeOnly end) =>
        $"{start.ToString("h:mm tt", CultureInfo.InvariantCulture)} – {end.ToString("h:mm tt", CultureInfo.InvariantCulture)}";

    private static string DesignSwatchClass(string cardDesignId) =>
        CardDesigns.FindById(cardDesignId)?.SwatchClass ?? "bg-neutral-400";
}
