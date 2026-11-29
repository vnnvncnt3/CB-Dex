using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

public interface ICardCatalogService
{
    event Action? CatalogChanged;

    Task<IReadOnlyList<CardDesignOption>> GetAllAsync(bool includeInactive = false);
    Task<CardDesignOption?> GetByIdAsync(string? id);
    CardDesignOption? FindByIdSync(string? id);
    string GetDisplayNameSync(string? id);
    Task<IReadOnlyDictionary<string, int>> GetUsageCountsAsync();
    Task<CardDesignSaveResult> CreateAsync(CardDesignOption option);
    Task<CardDesignSaveResult> UpdateAsync(CardDesignOption option);
    Task<ServiceResult> ToggleActiveAsync(string id);
    Task<ServiceResult> DeleteAsync(string id);
}
