using Cardbooth.Data;
using Cardbooth.Data.Rows;
using Cardbooth.Models;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;
using Supabase.Realtime;
using Supabase.Realtime.PostgresChanges;
using static Supabase.Gotrue.Constants;
using static Supabase.Postgrest.Constants;
using static Supabase.Realtime.PostgresChanges.PostgresChangesOptions;

namespace Cardbooth.Services;

public class SupabaseVendorNotificationService : IVendorNotificationService, IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(25);

    private readonly Supabase.Client _db;
    private readonly IGotrueClient<User, Session>.AuthEventHandler _authHandler;
    private readonly List<IVendorNotificationObserver> _observers = [];
    private List<VendorNotification> _notifications = [];
    private HashSet<Guid> _knownIds = [];
    private VendorNotification? _pendingTarget;
    private RealtimeChannel? _channel;
    private CancellationTokenSource? _pollCts;
    private bool _hasLoadedOnce;
    private bool _realtimeSubscribed;

    public event Action? NavigationRequested;
    public event Action? NotificationsChanged;

    public SupabaseVendorNotificationService(Supabase.Client db)
    {
        _db = db;
        _authHandler = (sender, state) =>
        {
            if (state == AuthState.SignedIn)
            {
                _ = StartForAuthenticatedVendorAsync();
            }
            else if (state == AuthState.SignedOut)
            {
                _ = StopAndClearAsync();
            }
        };
        _db.Auth.AddStateChangedListener(_authHandler);
    }

    public IReadOnlyList<VendorNotification> GetAll() => _notifications.ToList();

    public int UnreadCount => _notifications.Count(n => !n.IsRead);

    public async Task InitializeAsync()
    {
        if (_db.Auth.CurrentUser is not null)
        {
            await StartForAuthenticatedVendorAsync();
        }
    }

    public async Task RefreshAsync()
    {
        if (_db.Auth.CurrentUser is null)
        {
            ClearState();
            return;
        }

        await LoadFromDatabaseAsync(notifyNewUnread: _hasLoadedOnce);
    }

    public void MarkRead(Guid notificationId)
    {
        var index = _notifications.FindIndex(n => n.Id == notificationId);
        if (index >= 0 && !_notifications[index].IsRead)
        {
            _notifications[index] = _notifications[index] with { IsRead = true };
            NotificationsChanged?.Invoke();
        }

        _ = MarkReadRemoteAsync(notificationId);
    }

    public void MarkAllRead()
    {
        var changed = false;
        for (var i = 0; i < _notifications.Count; i++)
        {
            if (!_notifications[i].IsRead)
            {
                _notifications[i] = _notifications[i] with { IsRead = true };
                changed = true;
            }
        }

        if (changed)
        {
            NotificationsChanged?.Invoke();
        }

        _ = MarkAllReadRemoteAsync();
    }

    public void Attach(IVendorNotificationObserver observer)
    {
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    public void Detach(IVendorNotificationObserver observer) => _observers.Remove(observer);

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

    private async Task StartForAuthenticatedVendorAsync()
    {
        await LoadFromDatabaseAsync(notifyNewUnread: false);
        await EnsureRealtimeAsync();
        StartPollingLoop();
    }

    private async Task StopAndClearAsync()
    {
        StopPollingLoop();
        await TeardownRealtimeAsync();
        ClearState();
    }

    private void ClearState()
    {
        _notifications = [];
        _knownIds = [];
        _hasLoadedOnce = false;
        _pendingTarget = null;
        NotificationsChanged?.Invoke();
    }

    private async Task LoadFromDatabaseAsync(bool notifyNewUnread)
    {
        if (_db.Auth.CurrentUser is null) return;

        try
        {
            var response = await _db.From<VendorNotificationRow>()
                .Order("created_at", Ordering.Descending)
                .Limit(50)
                .Get();

            var latest = response.Models.Select(RowMapper.ToModel).ToList();
            var hasNewUnread = notifyNewUnread &&
                latest.Any(n => !n.IsRead && !_knownIds.Contains(n.Id));

            _notifications = latest;
            _knownIds = latest.Select(n => n.Id).ToHashSet();
            _hasLoadedOnce = true;

            NotificationsChanged?.Invoke();

            if (hasNewUnread)
            {
                NotifyObservers();
            }
        }
        catch (Exception ex)
        {
            DbErrors.Handle("load vendor_notifications", ex);
        }
    }

    private async Task EnsureRealtimeAsync()
    {
        if (_realtimeSubscribed || _db.Auth.CurrentUser is null) return;

        try
        {
            await _db.Realtime.ConnectAsync();
            var channel = _db.Realtime.Channel("vendor-notifications");
            channel.OnPostgresChange(
                (sender, change) =>
                {
                    _ = LoadFromDatabaseAsync(notifyNewUnread: true);
                },
                ListenType.Inserts,
                new PostgresChangesFilter { Table = "vendor_notifications" });

            await channel.Subscribe();
            _channel = channel;
            _realtimeSubscribed = true;
        }
        catch (Exception ex)
        {
            DbErrors.Handle("realtime vendor_notifications", ex);
        }
    }

    private async Task TeardownRealtimeAsync()
    {
        _realtimeSubscribed = false;
        var channel = _channel;
        _channel = null;

        if (channel is null) return;

        try
        {
            channel.Unsubscribe();
        }
        catch (Exception ex)
        {
            DbErrors.Handle("unsubscribe realtime", ex);
        }

        await Task.CompletedTask;
    }

    private void StartPollingLoop()
    {
        if (_pollCts is not null) return;

        var cts = new CancellationTokenSource();
        _pollCts = cts;
        _ = RunPollLoopAsync(cts.Token);
    }

    private void StopPollingLoop()
    {
        var cts = _pollCts;
        _pollCts = null;
        if (cts is null) return;

        cts.Cancel();
        cts.Dispose();
    }

    private async Task RunPollLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(PollInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                if (_db.Auth.CurrentUser is not null)
                {
                    await LoadFromDatabaseAsync(notifyNewUnread: true);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on sign-out or disposal.
        }
    }

    private async Task MarkReadRemoteAsync(Guid notificationId)
    {
        try
        {
            await _db.Rpc("mark_notification_read",
                new Dictionary<string, object> { ["p_id"] = notificationId });
        }
        catch (Exception ex)
        {
            DbErrors.Handle("mark_notification_read", ex);
        }
    }

    private async Task MarkAllReadRemoteAsync()
    {
        try
        {
            await _db.Rpc("mark_all_notifications_read", new Dictionary<string, object>());
        }
        catch (Exception ex)
        {
            DbErrors.Handle("mark_all_notifications_read", ex);
        }
    }

    private void NotifyObservers()
    {
        foreach (var observer in _observers.ToList())
        {
            _ = observer.OnNotificationPublishedAsync();
        }
    }

    public void Dispose()
    {
        _db.Auth.RemoveStateChangedListener(_authHandler);
        StopPollingLoop();
        _ = TeardownRealtimeAsync();
    }
}
