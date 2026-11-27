using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

public interface IBlockService
{
    Task<IReadOnlyList<BlockedDate>> GetAllAsync();
    Task<ServiceResult> BlockAsync(DateOnly date, string reason);
    Task<ServiceResult> UnblockManualAsync(Guid blockedDateId);
}
