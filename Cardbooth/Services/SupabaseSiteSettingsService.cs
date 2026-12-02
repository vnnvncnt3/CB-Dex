using Cardbooth.Data;
using Cardbooth.Data.Rows;
using Cardbooth.Models;
using static Supabase.Postgrest.Constants;

namespace Cardbooth.Services;

public class SupabaseSiteSettingsService : ISiteSettingsService
{
    private readonly Supabase.Client _db;
    private readonly SiteSettings _settings;
    private Guid? _vendorId;

    public SupabaseSiteSettingsService(Supabase.Client db, SiteSettings settings)
    {
        _db = db;
        _settings = settings;
    }

    // Anyone may read the setting; only the vendor may change it.
    public async Task LoadAsync()
    {
        try
        {
            var response = await _db.From<SiteSettingsRow>().Get();
            var row = response.Models.FirstOrDefault();
            if (row is null) return;

            _vendorId = row.VendorId;
            _settings.ChristmasMode = row.ChristmasMode;
        }
        catch (Exception ex)
        {
            DbErrors.Handle("load site_settings", ex);
        }
    }

    public async Task<ServiceResult> SetChristmasModeAsync(bool enabled)
    {
        try
        {
            if (_vendorId is null) await LoadAsync();
            if (_vendorId is null) return ServiceResult.Fail(DbErrors.Generic);

            await _db.From<SiteSettingsRow>()
                .Filter("vendor_id", Operator.Equals, _vendorId.Value.ToString())
                .Set(x => x.ChristmasMode, enabled)
                .Update();

            _settings.ChristmasMode = enabled;
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("update site_settings", ex));
        }
    }
}