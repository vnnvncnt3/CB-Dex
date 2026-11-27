using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Pages.Vendor.Dashboard;

public partial class Dashboard
{
    private bool _authorized;
    private IReadOnlyList<BookingRequest> _requests = [];
    private IReadOnlyList<BlockedDate> _blockedDates = [];
    private IReadOnlySet<DateOnly> _blockedDateSet = new HashSet<DateOnly>();
    private string? _actionMessage;
    private string? _actionError;

    [Inject] private IAuthService AuthService { get; set; } = default!;
    [Inject] private IBookingService BookingService { get; set; } = default!;
    [Inject] private IBlockService BlockService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private int PendingCount => _requests.Count(r => r.Status == BookingStatus.Pending);
    private int ApprovedCount => _requests.Count(r => r.Status == BookingStatus.Approved);

    protected override async Task OnInitializedAsync()
    {
        if (!AuthService.IsSignedIn)
        {
            Navigation.NavigateTo("/vendor/login", replace: true);
            return;
        }

        _authorized = true;
        await LoadDashboardDataAsync();
    }

    private async Task LoadDashboardDataAsync()
    {
        _requests = await BookingService.GetAllAsync();
        _blockedDates = await BlockService.GetAllAsync();
        _blockedDateSet = _blockedDates.Select(b => b.Date).ToHashSet();
    }

    private async Task HandleApproveAsync(Guid requestId)
    {
        _actionMessage = null;
        _actionError = null;

        var result = await BookingService.ApproveAsync(requestId);
        if (!result.Succeeded)
        {
            _actionError = result.ErrorMessage ?? "Could not approve request.";
            await LoadDashboardDataAsync();
            return;
        }

        _actionMessage = "Booking request approved and date blocked on the customer calendar.";
        await LoadDashboardDataAsync();
    }

    private async Task HandleDeclineAsync(Guid requestId)
    {
        _actionMessage = null;
        _actionError = null;

        var result = await BookingService.DeclineAsync(requestId);
        if (!result.Succeeded)
        {
            _actionError = result.ErrorMessage ?? "Could not decline request.";
            await LoadDashboardDataAsync();
            return;
        }

        _actionMessage = "Booking request declined. Its date remains open unless blocked separately.";
        await LoadDashboardDataAsync();
    }
}
