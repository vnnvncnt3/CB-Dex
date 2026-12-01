using Cardbooth.Models;

namespace Cardbooth.Services;

public interface IBlockService
{
    Task<IReadOnlyList<BlockedDate>> GetAllAsync();
    Task<ServiceResult> BlockAsync(DateOnly date, string reason);
    Task<ServiceResult> UnblockManualAsync(Guid blockedDateId);
}
