using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Pages.Vendor.Dashboard;

public partial class Dashboard : IDisposable
{
    private enum DashboardTab
    {
        Requests,
        BlockedDates,
        Catalog,
        Settings
    }

    private bool _authorized;
    private DashboardTab _activeTab = DashboardTab.Requests;
    private Guid? _focusedRequestId;
    private DateOnly? _focusedDate;
    private IReadOnlyList<BookingRequest> _requests = [];
    private IReadOnlyList<BlockedDate> _blockedDates = [];
    private IReadOnlySet<DateOnly> _blockedDateSet = new HashSet<DateOnly>();
    private int _activeCatalogCount;
    private string? _actionMessage;
    private string? _actionError;

    [Inject] private IAuthService AuthService { get; set; } = default!;
    [Inject] private IBookingService BookingService { get; set; } = default!;
    [Inject] private IBlockService BlockService { get; set; } = default!;
    [Inject] private ICardCatalogService CardCatalog { get; set; } = default!;
    [Inject] private IVendorNotificationService NotificationService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private SiteSettings Settings { get; set; } = default!;
    [Inject] private ISiteSettingsService SiteSettingsService { get; set; } = default!;

    private int PendingCount => _requests.Count(r => r.Status == BookingStatus.Pending);
    private int ApprovedCount => _requests.Count(r => r.Status == BookingStatus.Approved);

    private string TabButtonClass(DashboardTab tab) => _activeTab == tab
        ? "inline-flex items-center gap-2 rounded-xl bg-neutral-950 px-4 py-2 text-xs font-bold text-white shadow-sm"
        : "inline-flex items-center gap-2 rounded-xl border border-neutral-300 bg-white px-4 py-2 text-xs font-bold text-neutral-700 transition-colors hover:bg-neutral-100";

    private string TabCountClass(DashboardTab tab) => _activeTab == tab
        ? "rounded-full bg-white/20 px-2 py-0.5 text-[11px] font-bold text-white"
        : "rounded-full bg-neutral-100 px-2 py-0.5 text-[11px] font-semibold text-neutral-600";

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
        NotificationService.NavigationRequested += OnNotificationNavigationRequested;
        await LoadDashboardDataAsync();
        ApplyPendingNotificationTarget();
    }

    public void Dispose()
    {
        NotificationService.NavigationRequested -= OnNotificationNavigationRequested;
    }

    private void OnNotificationNavigationRequested()
    {
        _ = InvokeAsync(async () =>
        {
            await LoadDashboardDataAsync();
            ApplyPendingNotificationTarget();
            StateHasChanged();
        });
    }

    private void ApplyPendingNotificationTarget()
    {
        var target = NotificationService.ConsumeNavigationTarget();
        if (target is null) return;

        if (target.RequestId is { } reqId)
        {
            _activeTab = DashboardTab.Requests;
            _focusedRequestId = reqId;
            _focusedDate = null;
        }
        else if (target.EventDate is { } date)
        {
            _activeTab = DashboardTab.BlockedDates;
            _focusedDate = date;
            _focusedRequestId = null;
        }
        else
        {
            _activeTab = DashboardTab.Requests;
            _focusedRequestId = null;
            _focusedDate = null;
        }
    }

    private void SetTab(DashboardTab tab)
    {
        _activeTab = tab;
        _focusedRequestId = null;
        _focusedDate = null;
    }

    private async Task LoadDashboardDataAsync()
    {
        _requests = await BookingService.GetAllAsync();
        _blockedDates = await BlockService.GetAllAsync();
        _blockedDateSet = _blockedDates.Select(b => b.Date).ToHashSet();
        _activeCatalogCount = (await CardCatalog.GetAllAsync(includeInactive: false)).Count;
        await NotificationService.RefreshAsync();
    }

    private async Task ToggleChristmasModeAsync()
    {
        _actionMessage = null;
        _actionError = null;

        var result = await SiteSettingsService.SetChristmasModeAsync(!Settings.ChristmasMode);
        if (!result.Succeeded)
        {
            _actionError = result.ErrorMessage;
        }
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
