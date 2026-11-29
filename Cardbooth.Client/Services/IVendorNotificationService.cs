using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

/// <summary>
/// Observer-pattern notification service. Components attach/detach themselves to receive live updates.
/// TODO: Replace with Supabase Realtime during database integration.
/// </summary>
public interface IVendorNotificationService
{
    IReadOnlyList<VendorNotification> GetAll();
    int UnreadCount { get; }
    void Publish(NotificationKind kind, string title, string body, Guid? requestId = null, DateOnly? eventDate = null);
    void MarkRead(Guid notificationId);
    void MarkAllRead();
    void Attach(IVendorNotificationObserver observer);
    void Detach(IVendorNotificationObserver observer);

    void RequestNavigation(VendorNotification notification);
    VendorNotification? ConsumeNavigationTarget();
    event Action? NavigationRequested;
}
