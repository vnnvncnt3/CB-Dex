using System.Globalization;
using Cardbooth.Models;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Components.Shared;

public partial class CardTemplatePreview
{
    [Parameter, EditorRequired] public CardDesignOption Design { get; set; } = default!;
    [Parameter] public string? EventTitle { get; set; }
    [Parameter] public DateOnly? EventDate { get; set; }
    [Parameter] public TimeOnly? StartTime { get; set; }
    [Parameter] public TimeOnly? EndTime { get; set; }
    [Parameter] public string? Venue { get; set; }
    [Parameter] public int BaseRotateY { get; set; }
    [Parameter] public bool Interactive { get; set; } = true;

    private string CardOuterClass =>
        $"tilt-card rounded-2xl p-2 shadow-xl ring-1 ring-black/15 {Design.FrameClass}";

    private string TiltStyle => string.IsNullOrEmpty(Design.FrameStyle)
        ? $"--base-ry: {BaseRotateY}deg;"
        : $"--base-ry: {BaseRotateY}deg; {Design.FrameStyle}";

    private string TypeBadgeClass => Design.IconBadgeClass;

    private string StageBadge => Design.Category switch
    {
        CardDesignCategory.HolidaySpecial => "HOLIDAY",
        CardDesignCategory.PokemonType => "BASIC",
        CardDesignCategory.Standard => "CARDBOOTH",
        _ => "THEME"
    };

    private string CardTitle =>
        string.IsNullOrWhiteSpace(EventTitle) ? Design.Name : EventTitle.Trim();

    private string FormattedDate =>
        EventDate is { } date
            ? date.ToString("MMM d", CultureInfo.InvariantCulture)
            : "Pick Date";

    private string FormattedTime =>
        StartTime is { } start && EndTime is { } end
            ? $"{start.ToString("h:mm tt", CultureInfo.InvariantCulture)} – {end.ToString("h:mm tt", CultureInfo.InvariantCulture)}"
            : "8:00 AM – 10:00 PM";

    private string VenueText =>
        string.IsNullOrWhiteSpace(Venue) ? "Your Cebu Event Venue" : Venue.Trim();
}
