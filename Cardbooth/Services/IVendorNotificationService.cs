using Cardbooth.Models;

namespace Cardbooth.Services;

/// <summary>
/// Observer-pattern notification service backed by Supabase Realtime + polling fallback.
/// </summary>
public interface IVendorNotificationService
{
    IReadOnlyList<VendorNotification> GetAll();
    int UnreadCount { get; }
    Task InitializeAsync();
    Task RefreshAsync();
    void MarkRead(Guid notificationId);
    void MarkAllRead();
    void Attach(IVendorNotificationObserver observer);
    void Detach(IVendorNotificationObserver observer);

    void RequestNavigation(VendorNotification notification);
    VendorNotification? ConsumeNavigationTarget();
    event Action? NavigationRequested;
    event Action? NotificationsChanged;
}
