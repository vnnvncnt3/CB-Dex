using Cardbooth.Client.Models;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Customer;

public partial class HolidayPromoDeck
{
    [Parameter] public EventCallback<string> OnSelectHolidayDesign { get; set; }

    private IReadOnlyList<CardDesignOption> FeaturedHolidayDesigns { get; } =
    [
        CardDesigns.FindById("holiday-red")!,
        CardDesigns.FindById("holiday-green")!,
        CardDesigns.FindById("holiday-ice")!
    ];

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
