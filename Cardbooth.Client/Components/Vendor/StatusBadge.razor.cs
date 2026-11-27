using Cardbooth.Client.Models;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Vendor;

public partial class StatusBadge
{
    [Parameter, EditorRequired] public BookingStatus Status { get; set; }

    // Full Tailwind class strings so Tailwind 3.4.17 emits every status style.
    private string BadgeClass => Status switch
    {
        BookingStatus.Approved => "inline-flex items-center gap-1 rounded-full border border-holiday-green bg-type-grass-soft px-2.5 py-0.5 text-xs font-bold text-holiday-green",
        BookingStatus.Declined => "inline-flex items-center gap-1 rounded-full border border-holiday-red bg-type-fire-soft px-2.5 py-0.5 text-xs font-bold text-holiday-red",
        _ => "inline-flex items-center gap-1 rounded-full border border-holiday-gold bg-type-lightning-soft px-2.5 py-0.5 text-xs font-bold text-neutral-950"
    };

    private string Symbol => Status switch
    {
        BookingStatus.Approved => "✓",
        BookingStatus.Declined => "×",
        _ => "•"
    };

    private string Label => Status switch
    {
        BookingStatus.Approved => "Approved",
        BookingStatus.Declined => "Declined",
        _ => "Pending"
    };
}
