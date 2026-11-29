namespace Cardbooth.Client.Services;

/// <summary>
/// Observer pattern: components implement this to react to new vendor notifications.
/// </summary>
public interface IVendorNotificationObserver
{
    Task OnNotificationPublishedAsync();
}
