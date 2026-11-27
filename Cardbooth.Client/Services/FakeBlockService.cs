using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

// TODO: Replace FakeBlockService with the Supabase implementation during database integration.
public class FakeBlockService : IBlockService
{
    private readonly FakeCardboothStore _store;

    public FakeBlockService(FakeCardboothStore store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<BlockedDate>> GetAllAsync() =>
        Task.FromResult(_store.GetAllBlockedDates());

    public Task<ServiceResult> BlockAsync(DateOnly date, string reason) =>
        Task.FromResult(_store.BlockDate(date, reason));

    public Task<ServiceResult> UnblockManualAsync(Guid blockedDateId) =>
        Task.FromResult(_store.UnblockManual(blockedDateId));
}
