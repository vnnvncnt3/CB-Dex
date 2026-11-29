using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

// TODO: Replace FakeCardCatalogService with Supabase card_designs table queries during database integration.
public class FakeCardCatalogService : ICardCatalogService, IDisposable
{
    private readonly FakeCardboothStore _store;

    public event Action? CatalogChanged;

    public FakeCardCatalogService(FakeCardboothStore store)
    {
        _store = store;
        _store.CardCatalogChanged += HandleStoreCatalogChanged;
    }

    public Task<IReadOnlyList<CardDesignOption>> GetAllAsync(bool includeInactive = false) =>
        Task.FromResult(_store.GetCardDesigns(includeInactive));

    public Task<CardDesignOption?> GetByIdAsync(string? id) =>
        Task.FromResult(_store.FindCardDesignById(id));

    public CardDesignOption? FindByIdSync(string? id) =>
        _store.FindCardDesignById(id);

    public string GetDisplayNameSync(string? id) =>
        _store.FindCardDesignById(id)?.Name ?? CardDesigns.GetDisplayName(id);

    public Task<IReadOnlyDictionary<string, int>> GetUsageCountsAsync() =>
        Task.FromResult(_store.GetCardDesignUsageCounts());

    public Task<CardDesignSaveResult> CreateAsync(CardDesignOption option) =>
        Task.FromResult(_store.CreateCardDesign(option));

    public Task<CardDesignSaveResult> UpdateAsync(CardDesignOption option) =>
        Task.FromResult(_store.UpdateCardDesign(option));

    public Task<ServiceResult> ToggleActiveAsync(string id) =>
        Task.FromResult(_store.ToggleCardDesignActive(id));

    public Task<ServiceResult> DeleteAsync(string id) =>
        Task.FromResult(_store.DeleteCardDesign(id));

    private void HandleStoreCatalogChanged() => CatalogChanged?.Invoke();

    public void Dispose()
    {
        _store.CardCatalogChanged -= HandleStoreCatalogChanged;
    }
}
