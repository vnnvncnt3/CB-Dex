using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Components.Vendor;

public partial class NotificationBell : IVendorNotificationObserver, IDisposable
{
    private bool _open;
    private bool _pinging;

    [Inject] private IVendorNotificationService NotificationService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private IReadOnlyList<VendorNotification> Notifications => NotificationService.GetAll();
    private int UnreadCount => NotificationService.UnreadCount;

    private string BadgeText => UnreadCount > 9 ? "9+" : UnreadCount.ToString();

    private string AriaLabel => UnreadCount > 0
        ? $"Notifications ({UnreadCount} unread)"
        : "Notifications";

    protected override void OnInitialized()
    {
        NotificationService.Attach(this);
        NotificationService.NotificationsChanged += OnNotificationsChanged;
    }

    private void OnNotificationsChanged() => _ = InvokeAsync(StateHasChanged);

    public async Task OnNotificationPublishedAsync()
    {
        _pinging = true;
        await InvokeAsync(StateHasChanged);
        _ = StopPingAfterDelayAsync();
    }

    private async Task StopPingAfterDelayAsync()
    {
        await Task.Delay(1800);
        _pinging = false;
        await InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        NotificationService.Detach(this);
        NotificationService.NotificationsChanged -= OnNotificationsChanged;
    }

    private void Toggle() => _open = !_open;

    private void Close() => _open = false;

    private void MarkAllRead() => NotificationService.MarkAllRead();

    private void OpenNotification(VendorNotification item)
    {
        NotificationService.MarkRead(item.Id);
        _open = false;
        NotificationService.RequestNavigation(item);
        Navigation.NavigateTo("/vendor");
    }

    private static string ItemRowClass(bool isRead) => isRead
        ? "flex w-full items-start gap-2.5 bg-white px-4 py-3 text-left transition-colors hover:bg-neutral-50"
        : "flex w-full items-start gap-2.5 bg-type-lightning-soft/35 px-4 py-3 text-left transition-colors hover:bg-type-lightning-soft/55";

    private static string DestinationHint(VendorNotification item) =>
        item.RequestId is not null
            ? "Go to Booking Requests →"
            : item.EventDate is not null
                ? "Go to Blocked Dates →"
                : "Open Dashboard →";

    // Explicit Tailwind utility strings so Tailwind 3.4.17 generates every badge style.
    private static string KindBadgeClass(NotificationKind kind) => kind switch
    {
        NotificationKind.NewRequest => "rounded-full bg-type-water-soft px-2 py-0.5 text-[10px] font-bold text-neutral-900",
        NotificationKind.RequestApproved => "rounded-full bg-type-grass-soft px-2 py-0.5 text-[10px] font-bold text-holiday-green",
        NotificationKind.RequestDeclined or NotificationKind.BookingCancelled => "rounded-full bg-type-fire-soft px-2 py-0.5 text-[10px] font-bold text-holiday-red",
        _ => "rounded-full bg-neutral-200 px-2 py-0.5 text-[10px] font-bold text-neutral-800"
    };

    private static string KindLabel(NotificationKind kind) => kind switch
    {
        NotificationKind.NewRequest => "New Request",
        NotificationKind.RequestApproved => "Approved",
        NotificationKind.RequestDeclined => "Declined",
        NotificationKind.DateBlocked => "Blocked",
        NotificationKind.DateUnblocked => "Unblocked",
        NotificationKind.BookingCancelled => "Cancelled",
        _ => "Alert"
    };
}
