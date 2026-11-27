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
    [Inject] private SiteSettings Settings { get; set; } = default!;

    private int PendingCount => _requests.Count(r => r.Status == BookingStatus.Pending);
    private int ApprovedCount => _requests.Count(r => r.Status == BookingStatus.Approved);

    // Full Tailwind class strings for the toggle switch.
    private string ChristmasToggleClass => Settings.ChristmasMode
        ? "relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full bg-holiday-red transition-colors"
        : "relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full bg-neutral-300 transition-colors";

    private string ChristmasToggleKnobClass => Settings.ChristmasMode
        ? "pointer-events-none inline-block h-5 w-5 translate-x-5 rounded-full bg-white shadow-sm ring-0 transition-transform mt-0.5 ml-0.5"
        : "pointer-events-none inline-block h-5 w-5 translate-x-0 rounded-full bg-white shadow-sm ring-0 transition-transform mt-0.5 ml-0.5";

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

    private void ToggleChristmasMode()
    {
        Settings.ChristmasMode = !Settings.ChristmasMode;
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

    private async Task HandleCancelAsync(Guid requestId)
    {
        _actionMessage = null;
        _actionError = null;

        var result = await BookingService.CancelApprovedAsync(requestId);
        if (!result.Succeeded)
        {
            _actionError = result.ErrorMessage ?? "Could not cancel approved booking.";
            await LoadDashboardDataAsync();
            return;
        }

        _actionMessage = "Approved booking cancelled and date unblocked.";
        await LoadDashboardDataAsync();
    }
}
