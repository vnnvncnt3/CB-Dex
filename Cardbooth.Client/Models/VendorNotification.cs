namespace Cardbooth.Client.Models;

public enum NotificationKind
{
    NewRequest,
    RequestApproved,
    RequestDeclined,
    DateBlocked,
    DateUnblocked,
    BookingCancelled
}

public sealed record VendorNotification(
    Guid Id,
    NotificationKind Kind,
    string Title,
    string Body,
    DateTime CreatedAt,
    bool IsRead,
    Guid? RequestId = null,
    DateOnly? EventDate = null);
