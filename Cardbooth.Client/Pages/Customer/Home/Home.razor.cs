using Cardbooth.Client.Components.Customer;
using Cardbooth.Client.Models;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Pages.Customer.Home;

public partial class Home
{
    [Inject] private SiteSettings Settings { get; set; } = default!;

    private CalendarGrid? _calendarGrid;
    private DateOnly? _selectedDate = null;

    private async Task HandleBookingSubmittedAsync()
    {
        _selectedDate = null;
        if (_calendarGrid is not null)
        {
            await _calendarGrid.RefreshAsync();
        }
    }

    private async Task HandleDateUnavailableAsync()
    {
        _selectedDate = null;
        if (_calendarGrid is not null)
        {
            await _calendarGrid.RefreshAsync();
        }
    }
}
