using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Components.Customer;

public partial class CardDesignShowcase : IDisposable
{
    private IReadOnlyList<CardDesignOption> _allActiveDesigns = CardDesigns.All;

    [Inject] private ICardCatalogService CardCatalog { get; set; } = default!;

    [Parameter] public string SelectedDesignId { get; set; } = CardDesigns.DefaultId;
    [Parameter] public EventCallback<string> SelectedDesignIdChanged { get; set; }
    [Parameter] public bool ShowHolidayDesigns { get; set; } = true;
    [Parameter] public string? EventTitle { get; set; }
    [Parameter] public DateOnly? EventDate { get; set; }
    [Parameter] public TimeOnly? StartTime { get; set; }
    [Parameter] public TimeOnly? EndTime { get; set; }
    [Parameter] public string? Venue { get; set; }

    protected override async Task OnInitializedAsync()
    {
        CardCatalog.CatalogChanged += OnCatalogChanged;
        _allActiveDesigns = await CardCatalog.GetAllAsync(includeInactive: false);
    }

    public void Dispose()
    {
        CardCatalog.CatalogChanged -= OnCatalogChanged;
    }

    private void OnCatalogChanged() =>
        _ = InvokeAsync(async () =>
        {
            _allActiveDesigns = await CardCatalog.GetAllAsync(includeInactive: false);
            StateHasChanged();
        });

    private IReadOnlyList<CardDesignOption> VisibleDesigns
    {
        get
        {
            var categories = CardCatalog.GetCategoriesSync();
            var filtered = ShowHolidayDesigns
                ? _allActiveDesigns
                : _allActiveDesigns.Where(d => !IsHolidayDesign(d.Category, categories)).ToArray();
            return filtered.Count > 0 ? filtered : [CardDesigns.All[0]];
        }
    }

    private static bool IsHolidayDesign(string categoryId, IReadOnlyList<CardCategoryOption> categories) =>
        categories.FirstOrDefault(c => string.Equals(c.Id, categoryId, StringComparison.OrdinalIgnoreCase))?.IsHolidayGated
        ?? string.Equals(categoryId, CardDesignCategory.HolidaySpecial, StringComparison.OrdinalIgnoreCase);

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
