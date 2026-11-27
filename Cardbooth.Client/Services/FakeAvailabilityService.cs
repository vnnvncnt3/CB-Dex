namespace Cardbooth.Client.Services;

// TODO: Replace FakeAvailabilityService with the Supabase implementation during database integration.
public class FakeAvailabilityService : IAvailabilityService
{
    private readonly FakeCardboothStore _store;

    public FakeAvailabilityService(FakeCardboothStore store)
    {
        _store = store;
    }

    public Task<IReadOnlySet<DateOnly>> GetUnavailableDatesAsync(int year, int month) =>
        Task.FromResult(_store.GetUnavailableDates(year, month));

    public Task<bool> IsDateAvailableAsync(DateOnly date) =>
        Task.FromResult(_store.IsDateAvailable(date));
}
