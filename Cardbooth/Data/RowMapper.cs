using System.Globalization;
using Cardbooth.Data.Rows;
using Cardbooth.Models;

namespace Cardbooth.Data;

internal static class RowMapper
{
    public static DateOnly ParseDate(string value) =>
        DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static TimeOnly ParseTime(string value) =>
        TimeOnly.Parse(value, CultureInfo.InvariantCulture);

    public static DateTime ParseTimestamp(string value) =>
        DateTime.Parse(value, CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

    public static BookingStatus ParseStatus(string value) => value.ToLowerInvariant() switch
    {
        "approved" => BookingStatus.Approved,
        "declined" => BookingStatus.Declined,
        _ => BookingStatus.Pending
    };

    public static BookingRequest ToModel(BookingRequestRow r) => new()
    {
        Id = r.Id,
        ReferenceCode = r.ReferenceCode,
        Name = r.Name,
        Organization = r.Organization,
        ContactNumber = r.ContactNumber,
        EventDate = ParseDate(r.EventDate),
        StartTime = ParseTime(r.StartTime),
        EndTime = ParseTime(r.EndTime),
        Venue = r.Venue,
        CardDesign = r.CardDesignId,
        Notes = r.Notes,
        Status = ParseStatus(r.Status),
        CreatedAt = ParseTimestamp(r.CreatedAt)
    };

    // Lookup is exact-code only and returns a masked phone number and no internal id.
    public static BookingRequest ToModel(LookupRowDto r) => new()
    {
        Id = Guid.Empty,
        ReferenceCode = r.ReferenceCode,
        Name = r.Name,
        Organization = r.Organization,
        ContactNumber = r.ContactMasked,
        EventDate = ParseDate(r.EventDate),
        StartTime = ParseTime(r.StartTime),
        EndTime = ParseTime(r.EndTime),
        Venue = r.Venue,
        CardDesign = r.CardDesignId,
        Notes = r.Notes,
        Status = ParseStatus(r.Status),
        CreatedAt = ParseTimestamp(r.CreatedAt)
    };

    public static BlockedDate ToModel(BlockedDateRow r) => new()
    {
        Id = r.Id,
        Date = ParseDate(r.BlockedDate),
        Reason = r.Reason,
        Source = r.Source == "manual" ? BlockSource.Manual : BlockSource.ApprovedRequest,
        BookingRequestId = r.BookingRequestId
    };

    public static CardCategoryOption ToCategoryOption(CardCategoryRow r) => new(
        Id: r.Id,
        Name: r.Name,
        SortOrder: r.SortOrder,
        IsHolidayGated: r.IsHolidayGated);

    // Tailwind classes live in C# (so Tailwind can see them); custom colors override via inline styles when set.
    public static CardDesignOption ToOption(CardDesignRow r)
    {
        var category = string.IsNullOrWhiteSpace(r.Category) ? CardDesignCategory.Standard : r.Category;
        if (!string.IsNullOrWhiteSpace(r.CustomHeaderHex))
        {
            var headerHex = CardColorUtils.NormalizeHex(r.CustomHeaderHex);
            return new CardDesignOption(
                Id: r.Id,
                Name: r.Name,
                Category: category,
                SwatchClass: "bg-neutral-500",
                HeaderClass: "text-neutral-950",
                SoftSurfaceClass: "bg-neutral-100",
                FrameClass: "bg-neutral-400",
                IconBadgeClass: "border border-white/80",
                Description: string.IsNullOrWhiteSpace(r.Description) ? null : r.Description,
                IsActive: r.IsActive,
                IconKey: r.IconKey,
                Hp: r.Hp,
                CustomHeaderHex: headerHex,
                CustomFrameHex: string.IsNullOrWhiteSpace(r.CustomFrameHex) ? null : CardColorUtils.NormalizeHex(r.CustomFrameHex),
                CustomSurfaceHex: string.IsNullOrWhiteSpace(r.CustomSurfaceHex) ? null : CardColorUtils.NormalizeHex(r.CustomSurfaceHex),
                CustomIconDataUrl: string.IsNullOrWhiteSpace(r.IconDataUrl) ? null : r.IconDataUrl);
        }

        var palette = CardDesignPalettes.FindByKey(r.PaletteKey);
        return new CardDesignOption(
            Id: r.Id,
            Name: r.Name,
            Category: category,
            SwatchClass: palette.SwatchClass,
            HeaderClass: palette.HeaderClass,
            SoftSurfaceClass: palette.SoftSurfaceClass,
            FrameClass: palette.FrameClass,
            IconBadgeClass: palette.IconBadgeClass,
            Description: string.IsNullOrWhiteSpace(r.Description) ? null : r.Description,
            IsActive: r.IsActive,
            IconKey: r.IconKey,
            Hp: r.Hp,
            CustomIconDataUrl: string.IsNullOrWhiteSpace(r.IconDataUrl) ? null : r.IconDataUrl);
    }

    public static CardDesignRow ToRow(CardDesignOption o) => new()
    {
        Id = o.Id,
        Name = o.Name,
        Category = o.Category,
        PaletteKey = CardDesignPalettes.InferPaletteKey(o),
        IconKey = o.EffectiveIconKey,
        Hp = o.Hp,
        Description = o.Description,
        IsActive = o.IsActive,
        CustomHeaderHex = o.CustomHeaderHex,
        CustomFrameHex = o.CustomFrameHex,
        CustomSurfaceHex = o.CustomSurfaceHex,
        IconDataUrl = o.CustomIconDataUrl
    };

    public static NotificationKind ParseNotificationKind(string value) => value switch
    {
        "new_request" => NotificationKind.NewRequest,
        "request_approved" => NotificationKind.RequestApproved,
        "request_declined" => NotificationKind.RequestDeclined,
        "date_blocked" => NotificationKind.DateBlocked,
        "date_unblocked" => NotificationKind.DateUnblocked,
        "booking_cancelled" => NotificationKind.BookingCancelled,
        _ => NotificationKind.NewRequest
    };

    public static VendorNotification ToModel(VendorNotificationRow r) => new(
        Id: r.Id,
        Kind: ParseNotificationKind(r.Kind),
        Title: r.Title,
        Body: r.Body,
        CreatedAt: ParseTimestamp(r.CreatedAt),
        IsRead: !string.IsNullOrWhiteSpace(r.ReadAt),
        RequestId: r.RequestId,
        EventDate: string.IsNullOrWhiteSpace(r.EventDate) ? null : ParseDate(r.EventDate));

    public static CustomDateHours ToCustomDateHours(CustomDateHoursRow r) => new(
        Id: r.Id,
        Date: ParseDate(r.TargetDate),
        OpenTime: ParseTime(r.OpenTime),
        CloseTime: ParseTime(r.CloseTime),
        Note: string.IsNullOrWhiteSpace(r.Note) ? null : r.Note);
}