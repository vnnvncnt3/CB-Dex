using System.Globalization;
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

    public event Action? SettingsChanged;

    public SupabaseSiteSettingsService(Supabase.Client db, SiteSettings settings)
    {
        _db = db;
        _settings = settings;
    }

    // Anyone may read settings and custom date hours; only the vendor may change them.
    public async Task LoadAsync()
    {
        try
        {
            var response = await _db.From<SiteSettingsRow>().Get();
            var row = response.Models.FirstOrDefault();
            if (row is not null)
            {
                _vendorId = row.VendorId;
                _settings.ChristmasMode = row.ChristmasMode;
                _settings.WeekdayOpenTime = ParseTimeOrDefault(row.WeekdayOpenTime, BookingRules.OpenTime);
                _settings.WeekdayCloseTime = ParseTimeOrDefault(row.WeekdayCloseTime, BookingRules.CloseTime);
                _settings.SundayOpenTime = ParseTimeOrDefault(row.SundayOpenTime, BookingRules.SundayOpenTime);
                _settings.SundayCloseTime = ParseTimeOrDefault(row.SundayCloseTime, BookingRules.SundayCloseTime);
            }
        }
        catch (Exception ex)
        {
            DbErrors.Handle("load site_settings", ex);
            await TryLoadBasicSettingsAsync();
        }

        await LoadCustomDateHoursAsync();
        SettingsChanged?.Invoke();
    }

    private async Task TryLoadBasicSettingsAsync()
    {
        try
        {
            var response = await _db.From<SiteSettingsBasicRow>().Get();
            var row = response.Models.FirstOrDefault();
            if (row is null) return;

            _vendorId = row.VendorId;
            _settings.ChristmasMode = row.ChristmasMode;
        }
        catch (Exception ex)
        {
            DbErrors.Handle("load site_settings basic", ex);
        }
    }

    private async Task LoadCustomDateHoursAsync()
    {
        try
        {
            var response = await _db.From<CustomDateHoursRow>()
                .Order("target_date", Ordering.Ascending)
                .Get();

            _settings.CustomDateHours = response.Models
                .Select(RowMapper.ToCustomDateHours)
                .OrderBy(h => h.Date)
                .ToList();
        }
        catch (Exception ex)
        {
            DbErrors.Handle("load custom_date_hours", ex);
        }
    }

    public async Task<ServiceResult> SetChristmasModeAsync(bool enabled)
    {
        try
        {
            if (_vendorId is null) await LoadAsync();
            if (_vendorId is null) return ServiceResult.Fail(DbErrors.Generic);

            await _db.From<SiteSettingsBasicRow>()
                .Filter("vendor_id", Operator.Equals, _vendorId.Value.ToString())
                .Set(x => x.ChristmasMode, enabled)
                .Update();

            _settings.ChristmasMode = enabled;
            SettingsChanged?.Invoke();
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("update site_settings", ex));
        }
    }

    public async Task<ServiceResult> SetOperatingHoursAsync(
        TimeOnly weekdayOpen,
        TimeOnly weekdayClose,
        TimeOnly sundayOpen,
        TimeOnly sundayClose)
    {
        if (weekdayClose <= weekdayOpen)
            return ServiceResult.Fail("Monday – Saturday closing time must be after opening time.");
        if (sundayClose <= sundayOpen)
            return ServiceResult.Fail("Sunday closing time must be after opening time.");

        try
        {
            if (_vendorId is null) await LoadAsync();
            if (_vendorId is null) return ServiceResult.Fail(DbErrors.Generic);

            var wdOpen = FormatTime(weekdayOpen);
            var wdClose = FormatTime(weekdayClose);
            var sunOpen = FormatTime(sundayOpen);
            var sunClose = FormatTime(sundayClose);

            await _db.From<SiteSettingsRow>()
                .Filter("vendor_id", Operator.Equals, _vendorId.Value.ToString())
                .Set(x => x.WeekdayOpenTime, wdOpen)
                .Set(x => x.WeekdayCloseTime, wdClose)
                .Set(x => x.SundayOpenTime, sunOpen)
                .Set(x => x.SundayCloseTime, sunClose)
                .Update();

            _settings.WeekdayOpenTime = weekdayOpen;
            _settings.WeekdayCloseTime = weekdayClose;
            _settings.SundayOpenTime = sundayOpen;
            _settings.SundayCloseTime = sundayClose;
            SettingsChanged?.Invoke();
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("update operating hours", ex));
        }
    }

    public async Task<ServiceResult> UpsertCustomDateHoursAsync(
        DateOnly date,
        TimeOnly openTime,
        TimeOnly closeTime,
        string? note)
    {
        if (date < DateOnly.FromDateTime(DateTime.Today))
            return ServiceResult.Fail("Cannot set custom availability hours for a past date.");
        if (closeTime <= openTime)
            return ServiceResult.Fail("End time must be after start time.");

        var cleanNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (cleanNote is { Length: > 120 })
            return ServiceResult.Fail("Availability note cannot exceed 120 characters.");

        try
        {
            var openStr = FormatTime(openTime);
            var closeStr = FormatTime(closeTime);
            var existing = _settings.FindCustomHours(date);

            if (existing is not null)
            {
                await _db.From<CustomDateHoursRow>()
                    .Filter("id", Operator.Equals, existing.Id.ToString())
                    .Set(x => x.OpenTime, openStr)
                    .Set(x => x.CloseTime, closeStr)
                    .Set(x => x.Note!, cleanNote)
                    .Update();
            }
            else
            {
                var row = new CustomDateHoursRow
                {
                    Id = Guid.NewGuid(),
                    VendorId = _vendorId,
                    TargetDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    OpenTime = openStr,
                    CloseTime = closeStr,
                    Note = cleanNote
                };
                await _db.From<CustomDateHoursRow>().Insert(row);
            }

            await LoadCustomDateHoursAsync();
            SettingsChanged?.Invoke();
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("save custom_date_hours", ex));
        }
    }

    public async Task<ServiceResult> DeleteCustomDateHoursAsync(Guid id)
    {
        try
        {
            await _db.From<CustomDateHoursRow>()
                .Filter("id", Operator.Equals, id.ToString())
                .Delete();

            await LoadCustomDateHoursAsync();
            SettingsChanged?.Invoke();
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("delete custom_date_hours", ex));
        }
    }

    private static string FormatTime(TimeOnly time) =>
        time.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    private static TimeOnly ParseTimeOrDefault(string? raw, TimeOnly fallback) =>
        !string.IsNullOrWhiteSpace(raw) && TimeOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : fallback;
}
