namespace Cardbooth.Models;

public static class BookingRules
{
    // Days of notice required before an event. 0 means today is bookable.
    public const int MinNoticeDays = 0;

    // Default operating hours: 10:00 AM - 10:00 PM (Mon-Sat), 10:00 AM - 9:00 PM (Sunday).
    public static readonly TimeOnly OpenTime = new(10, 0);
    public static readonly TimeOnly CloseTime = new(22, 0);
    public static readonly TimeOnly SundayOpenTime = new(10, 0);
    public static readonly TimeOnly SundayCloseTime = new(21, 0);

    public static readonly TimeOnly DefaultStartTime = new(13, 0);
    public static readonly TimeOnly DefaultEndTime = new(17, 0);

    public static readonly IReadOnlyList<string> SuggestedVenues =
    [
        "3F, Ayala Malls Central Bloc, IT Park (CR8 Cebu)",
        "USC AS Building",
        "USC Talamban Campus"
    ];

    public static (TimeOnly OpenTime, TimeOnly CloseTime) GetDefaultHours(DateOnly? date) =>
        date?.DayOfWeek == DayOfWeek.Sunday
            ? (SundayOpenTime, SundayCloseTime)
            : (OpenTime, CloseTime);

    public static bool IsWithinOperatingHours(TimeOnly startTime, TimeOnly endTime, DateOnly? date = null)
    {
        var (open, close) = GetDefaultHours(date);
        return startTime >= open && endTime <= close && endTime > startTime;
    }
}
