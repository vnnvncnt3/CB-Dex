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
}