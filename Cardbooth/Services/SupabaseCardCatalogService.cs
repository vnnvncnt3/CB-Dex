using System.Text;
using Cardbooth.Data;
using Cardbooth.Data.Rows;
using Cardbooth.Models;
using static Supabase.Postgrest.Constants;

namespace Cardbooth.Services;

public class SupabaseCardCatalogService : ICardCatalogService
{
    private const string KeepOneMessage =
        "At least one active non-holiday card design must stay enabled for customers.";

    private readonly Supabase.Client _db;
    private List<CardDesignOption> _cache = [];
    private List<CardCategoryOption> _categoryCache = [.. CardDesigns.DefaultCategories];

    public event Action? CatalogChanged;

    public SupabaseCardCatalogService(Supabase.Client db) => _db = db;

    /// <summary>Reloads the card and category caches from the database. Keeps old caches on failure.</summary>
    public async Task RefreshAsync()
    {
        try
        {
            var catTask = _db.From<CardCategoryRow>()
                .Order("sort_order", Ordering.Ascending)
                .Order("created_at", Ordering.Ascending)
                .Get();
            var designTask = _db.From<CardDesignRow>()
                .Order("sort_order", Ordering.Ascending)
                .Order("created_at", Ordering.Ascending)
                .Get();

            try
            {
                var catResponse = await catTask;
                if (catResponse.Models.Count > 0)
                {
                    _categoryCache = catResponse.Models.Select(RowMapper.ToCategoryOption).ToList();
                }
            }
            catch (Exception ex)
            {
                DbErrors.Handle("load card_categories", ex);
            }

            var response = await designTask;
            _cache = response.Models.Select(RowMapper.ToOption).ToList();
        }
        catch (Exception ex)
        {
            DbErrors.Handle("load card_designs", ex);
        }
    }

    public async Task<IReadOnlyList<CardDesignOption>> GetAllAsync(bool includeInactive = false)
    {
        await RefreshAsync();
        return includeInactive ? _cache.ToList() : _cache.Where(d => d.IsActive).ToList();
    }

    public Task<CardDesignOption?> GetByIdAsync(string? id) => Task.FromResult(FindByIdSync(id));

    public CardDesignOption? FindByIdSync(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return _cache.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase))
               ?? CardDesigns.FindById(id);
    }

    public string GetDisplayNameSync(string? id) =>
        FindByIdSync(id)?.Name ?? CardDesigns.GetDisplayName(id);

    public async Task<IReadOnlyList<CardCategoryOption>> GetCategoriesAsync()
    {
        await RefreshAsync();
        return _categoryCache.ToList();
    }

    public IReadOnlyList<CardCategoryOption> GetCategoriesSync() => _categoryCache.ToList();

    public string GetCategoryLabelSync(string? categoryId)
    {
        if (string.IsNullOrWhiteSpace(categoryId)) return "Other";
        return _categoryCache.FirstOrDefault(c => string.Equals(c.Id, categoryId, StringComparison.OrdinalIgnoreCase))?.Name
               ?? CardDesigns.CategoryLabel(categoryId);
    }

    public async Task<CardCategorySaveResult> CreateCategoryAsync(string name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return CardCategorySaveResult.Fail("Please enter a category name.");
        if (trimmed.Length > 40)
            return CardCategorySaveResult.Fail("Category name cannot exceed 40 characters.");

        await RefreshAsync();
        if (_categoryCache.Any(c => string.Equals(c.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
            return CardCategorySaveResult.Fail($"A category named \"{trimmed}\" already exists.");

        var baseSlug = Slugify(trimmed);
        var slug = baseSlug;
        var suffix = 2;
        while (_categoryCache.Any(c => string.Equals(c.Id, slug, StringComparison.OrdinalIgnoreCase)))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var nextOrder = (_categoryCache.Count > 0 ? _categoryCache.Max(c => c.SortOrder) : 30) + 10;
        var row = new CardCategoryRow
        {
            Id = slug,
            Name = trimmed,
            SortOrder = nextOrder,
            IsHolidayGated = false
        };

        try
        {
            await _db.From<CardCategoryRow>().Insert(row);
            await RefreshAsync();
            CatalogChanged?.Invoke();
            return CardCategorySaveResult.Ok(RowMapper.ToCategoryOption(row));
        }
        catch (Exception ex) when (DbErrors.HasCode(ex, "23505"))
        {
            return CardCategorySaveResult.Fail($"A category named \"{trimmed}\" already exists.");
        }
        catch (Exception ex)
        {
            return CardCategorySaveResult.Fail(DbErrors.Handle("create card_category", ex));
        }
    }

    public async Task<CardCategorySaveResult> UpdateCategoryAsync(string id, string name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return CardCategorySaveResult.Fail("Please enter a category name.");
        if (trimmed.Length > 40)
            return CardCategorySaveResult.Fail("Category name cannot exceed 40 characters.");

        await RefreshAsync();
        var existing = _categoryCache.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
            return CardCategorySaveResult.Fail("Category was not found.");

        if (_categoryCache.Any(c => !string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase)
                                    && string.Equals(c.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
            return CardCategorySaveResult.Fail($"Another category named \"{trimmed}\" already exists.");

        try
        {
            await _db.From<CardCategoryRow>()
                .Filter("id", Operator.Equals, existing.Id)
                .Set(x => x.Name, trimmed)
                .Update();
            await RefreshAsync();
            CatalogChanged?.Invoke();
            return CardCategorySaveResult.Ok(existing with { Name = trimmed });
        }
        catch (Exception ex) when (DbErrors.HasCode(ex, "23505"))
        {
            return CardCategorySaveResult.Fail($"Another category named \"{trimmed}\" already exists.");
        }
        catch (Exception ex)
        {
            return CardCategorySaveResult.Fail(DbErrors.Handle("update card_category", ex));
        }
    }

    public async Task<ServiceResult> DeleteCategoryAsync(string id)
    {
        await RefreshAsync();
        var existing = _categoryCache.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));
        if (existing is null) return ServiceResult.Fail("Category was not found.");
        if (_categoryCache.Count <= 1)
            return ServiceResult.Fail("At least one category must remain.");
        if (existing.IsHolidayGated)
            return ServiceResult.Fail("The seasonal Holiday category cannot be deleted (it controls Christmas Mode). You can rename it if needed.");

        if (_cache.Any(d => string.Equals(d.Category, existing.Id, StringComparison.OrdinalIgnoreCase)))
            return ServiceResult.Fail("Move or delete all card templates inside this category before removing it.");

        try
        {
            await _db.From<CardCategoryRow>()
                .Filter("id", Operator.Equals, existing.Id)
                .Delete();
            await RefreshAsync();
            CatalogChanged?.Invoke();
            return ServiceResult.Ok();
        }
        catch (Exception ex) when (DbErrors.HasCode(ex, "23503"))
        {
            return ServiceResult.Fail("Move or delete all card templates inside this category before removing it.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("delete card_category", ex));
        }
    }

    // Vendor only: visitors can't read booking_requests, so this returns empty for them.
    public async Task<IReadOnlyDictionary<string, int>> GetUsageCountsAsync()
    {
        try
        {
            var response = await _db.From<BookingDesignRow>().Select("card_design_id").Get();
            return response.Models
                .Where(r => !string.IsNullOrWhiteSpace(r.CardDesignId))
                .GroupBy(r => r.CardDesignId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            DbErrors.Handle("card design usage counts", ex);
            return new Dictionary<string, int>();
        }
    }

    public async Task<CardDesignSaveResult> CreateAsync(CardDesignOption option)
    {
        var name = option.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return CardDesignSaveResult.Fail("Please enter a template name.");

        await RefreshAsync();
        if (_cache.Any(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase)))
            return CardDesignSaveResult.Fail($"A card design named \"{name}\" already exists.");

        var baseSlug = Slugify(name);
        var slug = baseSlug;
        var suffix = 2;
        while (_cache.Any(d => string.Equals(d.Id, slug, StringComparison.OrdinalIgnoreCase)))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var created = option with { Id = slug, Name = name, Description = Clean(option.Description) };

        try
        {
            await _db.From<CardDesignRow>().Insert(RowMapper.ToRow(created));
            await RefreshAsync();
            CatalogChanged?.Invoke();
            return CardDesignSaveResult.Ok(created);
        }
        catch (Exception ex) when (DbErrors.HasCode(ex, "23505"))
        {
            return CardDesignSaveResult.Fail($"A card design named \"{name}\" already exists.");
        }
        catch (Exception ex)
        {
            return CardDesignSaveResult.Fail(DbErrors.Handle("create card design", ex));
        }
    }

    public async Task<CardDesignSaveResult> UpdateAsync(CardDesignOption option)
    {
        await RefreshAsync();
        if (!_cache.Any(d => string.Equals(d.Id, option.Id, StringComparison.OrdinalIgnoreCase)))
            return CardDesignSaveResult.Fail("Card design was not found.");

        var name = option.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return CardDesignSaveResult.Fail("Please enter a template name.");

        if (_cache.Any(d => !string.Equals(d.Id, option.Id, StringComparison.OrdinalIgnoreCase)
                            && string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase)))
            return CardDesignSaveResult.Fail($"Another card design named \"{name}\" already exists.");

        var updated = option with { Name = name, Description = Clean(option.Description) };

        if (!updated.IsActive && !HasOtherActiveNonHoliday(updated.Id))
            return CardDesignSaveResult.Fail(KeepOneMessage);

        try
        {
            await _db.From<CardDesignRow>().Update(RowMapper.ToRow(updated));
            await RefreshAsync();
            CatalogChanged?.Invoke();
            return CardDesignSaveResult.Ok(updated);
        }
        catch (Exception ex) when (DbErrors.HasCode(ex, "23505"))
        {
            return CardDesignSaveResult.Fail($"Another card design named \"{name}\" already exists.");
        }
        catch (Exception ex)
        {
            return CardDesignSaveResult.Fail(DbErrors.Handle("update card design", ex));
        }
    }

    public async Task<ServiceResult> ToggleActiveAsync(string id)
    {
        await RefreshAsync();
        var existing = _cache.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
        if (existing is null) return ServiceResult.Fail("Card design was not found.");

        if (existing.IsActive && !HasOtherActiveNonHoliday(existing.Id))
            return ServiceResult.Fail(KeepOneMessage);

        try
        {
            await _db.From<CardDesignRow>()
                .Filter("id", Operator.Equals, existing.Id)
                .Set(x => x.IsActive, !existing.IsActive)
                .Update();
            await RefreshAsync();
            CatalogChanged?.Invoke();
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("toggle card design", ex));
        }
    }

    public async Task<ServiceResult> DeleteAsync(string id)
    {
        await RefreshAsync();
        var existing = _cache.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
        if (existing is null) return ServiceResult.Fail("Card design was not found.");

        if (existing.IsActive && !HasOtherActiveNonHoliday(existing.Id))
            return ServiceResult.Fail("At least one active non-holiday card design must remain available.");

        try
        {
            await _db.From<CardDesignRow>()
                .Filter("id", Operator.Equals, existing.Id)
                .Delete();
            await RefreshAsync();
            CatalogChanged?.Invoke();
            return ServiceResult.Ok();
        }
        catch (Exception ex) when (DbErrors.HasCode(ex, "23503"))
        {
            return ServiceResult.Fail(
                "This design is referenced by existing bookings. Deactivate it instead so past bookings keep their card preview.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle("delete card design", ex));
        }
    }

    private bool IsHolidayCategory(string categoryId) =>
        _categoryCache.FirstOrDefault(c => string.Equals(c.Id, categoryId, StringComparison.OrdinalIgnoreCase))?.IsHolidayGated
        ?? string.Equals(categoryId, CardDesignCategory.HolidaySpecial, StringComparison.OrdinalIgnoreCase);

    private bool HasOtherActiveNonHoliday(string excludedId) =>
        _cache.Any(d => !string.Equals(d.Id, excludedId, StringComparison.OrdinalIgnoreCase)
                        && d.IsActive
                        && !IsHolidayCategory(d.Category));

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Slugify(string name)
    {
        var sb = new StringBuilder();
        var prevDash = false;
        foreach (var ch in name.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(ch))
            {
                sb.Append(ch);
                prevDash = false;
            }
            else if (!prevDash && sb.Length > 0)
            {
                sb.Append('-');
                prevDash = true;
            }
        }

        var result = sb.ToString().Trim('-');
        return string.IsNullOrEmpty(result) ? "custom-card" : result;
    }
}
