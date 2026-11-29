using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

// TODO: Replace with Supabase Realtime notification service during database integration.
public class FakeVendorNotificationService : IVendorNotificationService
{
    private readonly List<VendorNotification> _notifications = [];
    private readonly List<IVendorNotificationObserver> _observers = [];
    private VendorNotification? _pendingTarget;

    public event Action? NavigationRequested;

    public FakeVendorNotificationService()
    {
        // Seed sample notifications linked to seeded requests/dates so clicking opens their exact row.
        _notifications.Add(new VendorNotification(
            Guid.NewGuid(),
            NotificationKind.NewRequest,
            "New Request: CSIT Year-End Socials",
            "Paolo Tan requested Dec 19, 2026 at USC AS Building.",
            new DateTime(2026, 11, 26, 11, 0, 0, DateTimeKind.Utc),
            IsRead: true,
            RequestId: Guid.Parse("11111111-1111-1111-1111-111111111103"),
            EventDate: new DateOnly(2026, 12, 19)));

        _notifications.Add(new VendorNotification(
            Guid.NewGuid(),
            NotificationKind.NewRequest,
            "New Request: IT Park Creators Meetup",
            "Bea Mendoza requested Dec 19, 2026 at 3F, Ayala Malls Central Bloc.",
            new DateTime(2026, 11, 27, 8, 45, 0, DateTimeKind.Utc),
            IsRead: false,
            RequestId: Guid.Parse("11111111-1111-1111-1111-111111111104"),
            EventDate: new DateOnly(2026, 12, 19)));

        _notifications.Add(new VendorNotification(
            Guid.NewGuid(),
            NotificationKind.NewRequest,
            "New Request: Cebu Collectors Night",
            "Kevin Uy requested Dec 20, 2026 (date currently blocked).",
            new DateTime(2026, 11, 27, 13, 20, 0, DateTimeKind.Utc),
            IsRead: false,
            RequestId: Guid.Parse("11111111-1111-1111-1111-111111111105"),
            EventDate: new DateOnly(2026, 12, 20)));
    }

    public IReadOnlyList<VendorNotification> GetAll() =>
        _notifications.OrderByDescending(n => n.CreatedAt).ToList();

    public int UnreadCount => _notifications.Count(n => !n.IsRead);

    public void Publish(NotificationKind kind, string title, string body, Guid? requestId = null, DateOnly? eventDate = null)
    {
        _notifications.Add(new VendorNotification(
            Guid.NewGuid(),
            kind,
            title,
            body,
            DateTime.UtcNow,
            IsRead: false,
            RequestId: requestId,
            EventDate: eventDate));

        foreach (var observer in _observers.ToList())
        {
            _ = observer.OnNotificationPublishedAsync();
        }
    }

    public void MarkRead(Guid notificationId)
    {
        var index = _notifications.FindIndex(n => n.Id == notificationId);
        if (index >= 0 && !_notifications[index].IsRead)
        {
            _notifications[index] = _notifications[index] with { IsRead = true };
        }
    }

    public void MarkAllRead()
    {
        for (var i = 0; i < _notifications.Count; i++)
        {
            if (!_notifications[i].IsRead)
            {
                _notifications[i] = _notifications[i] with { IsRead = true };
            }
        }
    }

    public void Attach(IVendorNotificationObserver observer)
    {
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    public void Detach(IVendorNotificationObserver observer)
    {
        _observers.Remove(observer);
    }

    public void RequestNavigation(VendorNotification notification)
    {
        _pendingTarget = notification;
        NavigationRequested?.Invoke();
    }

    public VendorNotification? ConsumeNavigationTarget()
    {
        var target = _pendingTarget;
        _pendingTarget = null;
        return target;
    }
}
