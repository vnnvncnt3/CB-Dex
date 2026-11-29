using Cardbooth.Client.Models;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Customer;

public partial class CardDesignShowcase
{
    private static readonly IReadOnlyList<CardDesignOption> NonHolidayDesigns =
        CardDesigns.All.Where(d => d.Category != CardDesignCategory.HolidaySpecial).ToArray();

    [Parameter] public string SelectedDesignId { get; set; } = CardDesigns.DefaultId;
    [Parameter] public EventCallback<string> SelectedDesignIdChanged { get; set; }
    [Parameter] public bool ShowHolidayDesigns { get; set; } = true;
    [Parameter] public string? EventTitle { get; set; }
    [Parameter] public DateOnly? EventDate { get; set; }
    [Parameter] public TimeOnly? StartTime { get; set; }
    [Parameter] public TimeOnly? EndTime { get; set; }
    [Parameter] public string? Venue { get; set; }

    private IReadOnlyList<CardDesignOption> VisibleDesigns =>
        ShowHolidayDesigns ? CardDesigns.All : NonHolidayDesigns;

    private CardDesignOption ActiveDesign =>
        VisibleDesigns.FirstOrDefault(d => string.Equals(d.Id, SelectedDesignId, StringComparison.OrdinalIgnoreCase))
        ?? VisibleDesigns[0];

    private int ActiveIndex
    {
        get
        {
            for (var i = 0; i < VisibleDesigns.Count; i++)
            {
                if (string.Equals(VisibleDesigns[i].Id, ActiveDesign.Id, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return 0;
        }
    }

    private CardDesignOption PreviousDesign =>
        VisibleDesigns[(ActiveIndex - 1 + VisibleDesigns.Count) % VisibleDesigns.Count];

    private CardDesignOption NextDesign =>
        VisibleDesigns[(ActiveIndex + 1) % VisibleDesigns.Count];

    private Task SelectPreviousAsync() => SelectedDesignIdChanged.InvokeAsync(PreviousDesign.Id);

    private Task SelectNextAsync() => SelectedDesignIdChanged.InvokeAsync(NextDesign.Id);
}
