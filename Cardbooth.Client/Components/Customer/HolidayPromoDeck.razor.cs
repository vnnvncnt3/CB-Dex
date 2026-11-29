using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Customer;

public partial class HolidayPromoDeck : IDisposable
{
    [Inject] private ICardCatalogService CardCatalog { get; set; } = default!;

    [Parameter] public EventCallback<string> OnSelectHolidayDesign { get; set; }

    private IReadOnlyList<CardDesignOption> FeaturedHolidayDesigns { get; set; } = [];

    protected override async Task OnInitializedAsync()
    {
        CardCatalog.CatalogChanged += OnCatalogChanged;
        await LoadDesignsAsync();
    }

    public void Dispose()
    {
        CardCatalog.CatalogChanged -= OnCatalogChanged;
    }

    private void OnCatalogChanged() =>
        _ = InvokeAsync(async () =>
        {
            await LoadDesignsAsync();
            StateHasChanged();
        });

    private async Task LoadDesignsAsync()
    {
        var active = await CardCatalog.GetAllAsync(includeInactive: false);
        FeaturedHolidayDesigns = active
            .Where(d => d.Category == CardDesignCategory.HolidaySpecial)
            .Take(3)
            .ToList();
    }

    private Task SelectHolidayCardAsync(string designId) =>
        OnSelectHolidayDesign.InvokeAsync(designId);

    // Complete Tailwind strings for left / center / right fanned card angles.
    private static string CardWrapperClass(int index) => index switch
    {
        0 => "w-full max-w-[235px] sm:-mr-4 sm:w-56 sm:-rotate-6 sm:translate-y-2 sm:z-0 transition-transform hover:z-20 sm:hover:scale-105",
        1 => "w-full max-w-[245px] sm:w-60 sm:z-10 transition-transform sm:hover:scale-105",
        _ => "w-full max-w-[235px] sm:-ml-4 sm:w-56 sm:rotate-6 sm:translate-y-2 sm:z-0 transition-transform hover:z-20 sm:hover:scale-105"
    };
}
