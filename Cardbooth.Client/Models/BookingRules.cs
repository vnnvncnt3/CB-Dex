namespace Cardbooth.Client.Models;

public static class BookingRules
{
    // Days of notice required before an event. 0 means today is bookable.
    public const int MinNoticeDays = 0;

    // Placeholder operating hours (to be confirmed with vendor and documented in README).
    public static readonly TimeOnly OpenTime = new(8, 0);
    public static readonly TimeOnly CloseTime = new(22, 0);

    public static readonly TimeOnly DefaultStartTime = new(13, 0);
    public static readonly TimeOnly DefaultEndTime = new(17, 0);

    public static readonly IReadOnlyList<string> SuggestedVenues =
    [
        "3F, Ayala Malls Central Bloc, IT Park (CR8 Cebu)",
        "USC AS Building",
        "USC Talamban Campus"
    ];

    public static bool IsWithinOperatingHours(TimeOnly startTime, TimeOnly endTime) =>
        startTime >= OpenTime && endTime <= CloseTime && endTime > startTime;
}
