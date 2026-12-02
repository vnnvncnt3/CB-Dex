using System.Globalization;
using Cardbooth.Data;
using Cardbooth.Data.Rows;
using Cardbooth.Models;
using static Supabase.Postgrest.Constants;

namespace Cardbooth.Services;

public class SupabaseBlockService : IBlockService
{
    private readonly Supabase.Client _db;

    public SupabaseBlockService(Supabase.Client db) => _db = db;

    public async Task<IReadOnlyList<BlockedDate>> GetAllAsync()
    {
        try
        {
            var response = await _db.From<BlockedDateRow>()
                .Order("blocked_date", Ordering.Ascending)
                .Get();
            return response.Models.Select(RowMapper.ToModel).ToList();
        }
        catch (Exception ex)
        {
            DbErrors.Handle("load blocked_dates", ex);
            return [];
        }
    }

    public async Task<ServiceResult> BlockAsync(DateOnly date, string reason)
    {
        try
        {
            await _db.Rpc("block_date", new Dictionary<string, object>
            {
                ["p_date"] = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["p_reason"] = reason
            });
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("block_date", ex));
        }
    }

    public async Task<ServiceResult> UnblockManualAsync(Guid blockedDateId)
    {
        try
        {
            await _db.Rpc("unblock_manual_date", new Dictionary<string, object> { ["p_id"] = blockedDateId });
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("unblock_manual_date", ex));
        }
    }
}