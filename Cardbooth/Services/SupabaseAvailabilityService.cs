using System.Globalization;
using Cardbooth.Data;

namespace Cardbooth.Services;

public class SupabaseAvailabilityService : IAvailabilityService
{
    private readonly Supabase.Client _db;

    public SupabaseAvailabilityService(Supabase.Client db) => _db = db;

    public async Task<IReadOnlySet<DateOnly>> GetUnavailableDatesAsync(int year, int month)
    {
        try
        {
            var dates = await _db.Rpc<List<string>>("get_unavailable_dates",
                new Dictionary<string, object> { ["p_year"] = year, ["p_month"] = month });
            return (dates ?? []).Select(RowMapper.ParseDate).ToHashSet();
        }
        catch (Exception ex)
        {
            DbErrors.Handle("get_unavailable_dates", ex);
            return new HashSet<DateOnly>(); // the server re-checks on submit, so this is safe
        }
    }

    public async Task<bool> IsDateAvailableAsync(DateOnly date)
    {
        try
        {
            return await _db.Rpc<bool>("is_date_available", new Dictionary<string, object>
            {
                ["p_date"] = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            });
        }
        catch (Exception ex)
        {
            DbErrors.Handle("is_date_available", ex);
            return false; // fail closed
        }
    }
}