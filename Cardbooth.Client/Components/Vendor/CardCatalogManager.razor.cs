using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Vendor;

public partial class CardCatalogManager : IDisposable
{
    private static readonly CardDesignCategory?[] CategoryFilters =
    [
        null,
        CardDesignCategory.Standard,
        CardDesignCategory.HolidaySpecial,
        CardDesignCategory.PokemonType
    ];

    private IReadOnlyList<CardDesignOption> _designs = [];
    private IReadOnlyDictionary<string, int> _usageCounts = new Dictionary<string, int>();
    private CardDesignCategory? _categoryFilter;
    private string _searchQuery = string.Empty;
    private bool _isEditorOpen;
    private bool _saving;
    private string? _pendingDeleteId;
    private string? _statusMessage;
    private string? _errorMessage;
    private CardDesignFormModel _editorModel = new();

    [Inject] private ICardCatalogService CardCatalog { get; set; } = default!;

    [Parameter] public EventCallback OnCatalogUpdated { get; set; }

    private bool IsEditing => !string.IsNullOrWhiteSpace(_editorModel.EditingId);

    private CardDesignPalette ActivePalette => CardDesignPalettes.FindByKey(_editorModel.PaletteKey);

    private CardDesignOption EditorPreviewDesign =>
        _editorModel.ToCardDesignOption(_editorModel.EditingId ?? "preview") with
        {
            Name = string.IsNullOrWhiteSpace(_editorModel.Name) ? "New Template" : _editorModel.Name.Trim()
        };

    private IReadOnlyList<CardDesignOption> FilteredDesigns =>
        _designs
            .Where(d => _categoryFilter is null || d.Category == _categoryFilter)
            .Where(d => string.IsNullOrWhiteSpace(_searchQuery) ||
                        d.Name.Contains(_searchQuery.Trim(), StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrWhiteSpace(d.Description) && d.Description.Contains(_searchQuery.Trim(), StringComparison.OrdinalIgnoreCase)))
            .ToList();

    protected override async Task OnInitializedAsync()
    {
        CardCatalog.CatalogChanged += OnCatalogChanged;
        await LoadCatalogAsync();
    }

    public void Dispose()
    {
        CardCatalog.CatalogChanged -= OnCatalogChanged;
    }

    private void OnCatalogChanged() =>
        _ = InvokeAsync(async () =>
        {
            await LoadCatalogAsync();
            StateHasChanged();
        });

    private async Task LoadCatalogAsync()
    {
        _designs = await CardCatalog.GetAllAsync(includeInactive: true);
        _usageCounts = await CardCatalog.GetUsageCountsAsync();
    }

    private int GetUsageCount(string id) =>
        _usageCounts.TryGetValue(id, out var count) ? count : 0;

    private void SetCategoryFilter(CardDesignCategory? category)
    {
        _categoryFilter = category;
    }

    private void OpenCreateEditor()
    {
        _statusMessage = null;
        _errorMessage = null;
        _pendingDeleteId = null;
        _editorModel = new CardDesignFormModel
        {
            Category = _categoryFilter ?? CardDesignCategory.PokemonType,
            PaletteKey = _categoryFilter == CardDesignCategory.HolidaySpecial ? "holiday-red" : "fire",
            IconKey = _categoryFilter == CardDesignCategory.HolidaySpecial ? "holiday-red" : "fire",
            Hp = 240,
            IsActive = true
        };
        _isEditorOpen = true;
    }

    private void OpenEditEditor(CardDesignOption design)
    {
        _statusMessage = null;
        _errorMessage = null;
        _pendingDeleteId = null;
        _editorModel = CardDesignFormModel.FromExisting(design);
        _isEditorOpen = true;
    }

    private void CloseEditor()
    {
        _isEditorOpen = false;
    }

    private void SelectPalette(string key) => _editorModel.PaletteKey = key;

    private void SelectIcon(string key) => _editorModel.IconKey = key;

    private async Task HandleSaveAsync()
    {
        if (_saving) return;
        _saving = true;
        _statusMessage = null;
        _errorMessage = null;

        try
        {
            var option = _editorModel.ToCardDesignOption(_editorModel.EditingId ?? string.Empty);
            var result = IsEditing
                ? await CardCatalog.UpdateAsync(option)
                : await CardCatalog.CreateAsync(option);

            if (!result.Succeeded || result.Design is null)
            {
                _errorMessage = result.ErrorMessage ?? "Could not save card template.";
                return;
            }

            _statusMessage = IsEditing
                ? $"Updated \"{result.Design.Name}\" template."
                : $"Created \"{result.Design.Name}\" template.";
            _isEditorOpen = false;
            await LoadCatalogAsync();
            await OnCatalogUpdated.InvokeAsync();
        }
        finally
        {
            _saving = false;
        }
    }

    private async Task HandleToggleActiveAsync(string id)
    {
        _statusMessage = null;
        _errorMessage = null;
        _pendingDeleteId = null;

        var result = await CardCatalog.ToggleActiveAsync(id);
        if (!result.Succeeded)
        {
            _errorMessage = result.ErrorMessage ?? "Could not update template visibility.";
            return;
        }

        await LoadCatalogAsync();
        var updated = _designs.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
        _statusMessage = updated is { IsActive: true }
            ? $"\"{updated.Name}\" is now active for customers."
            : $"\"{updated?.Name ?? id}\" is now hidden from new bookings.";
        await OnCatalogUpdated.InvokeAsync();
    }

    private void RequestDelete(string id)
    {
        _pendingDeleteId = id;
        _statusMessage = null;
        _errorMessage = null;
    }

    private void CancelDelete() => _pendingDeleteId = null;

    private async Task ConfirmDeleteAsync(string id)
    {
        _statusMessage = null;
        _errorMessage = null;
        var existingName = _designs.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase))?.Name ?? id;

        var result = await CardCatalog.DeleteAsync(id);
        _pendingDeleteId = null;

        if (!result.Succeeded)
        {
            _errorMessage = result.ErrorMessage ?? "Could not delete card template.";
            return;
        }

        _statusMessage = $"Deleted \"{existingName}\" template.";
        await LoadCatalogAsync();
        await OnCatalogUpdated.InvokeAsync();
    }

    // Complete Tailwind class strings so Tailwind 3.4.17 scans every state.
    private string CategoryFilterButtonClass(CardDesignCategory? category) => category == _categoryFilter
        ? "rounded-full bg-neutral-950 px-3 py-1 text-xs font-bold text-white"
        : "rounded-full border border-neutral-300 bg-neutral-50 px-3 py-1 text-xs font-semibold text-neutral-700 hover:bg-neutral-100";

    private static string CardContainerClass(bool isActive) => isActive
        ? "flex flex-col justify-between rounded-2xl border border-neutral-300 bg-white p-3.5 shadow-sm"
        : "flex flex-col justify-between rounded-2xl border border-dashed border-neutral-300 bg-neutral-50/80 p-3.5 opacity-80";

    private static string StatusBadgeClass(bool isActive) => isActive
        ? "rounded-full bg-type-grass-soft px-2 py-0.5 font-bold text-holiday-green"
        : "rounded-full bg-neutral-200 px-2 py-0.5 font-bold text-neutral-600";

    private static string PaletteButtonClass(bool selected) => selected
        ? "flex items-center gap-1.5 rounded-lg border-2 border-neutral-950 bg-accent/15 px-2 py-1.5 text-left ring-1 ring-accent"
        : "flex items-center gap-1.5 rounded-lg border border-neutral-300 bg-white px-2 py-1.5 text-left hover:bg-neutral-50";

    private static string IconButtonClass(bool selected) => selected
        ? "flex items-center justify-center rounded-lg border-2 border-neutral-950 bg-accent/20 p-1.5 ring-1 ring-accent"
        : "flex items-center justify-center rounded-lg border border-neutral-300 bg-white p-1.5 hover:bg-neutral-50";

    private static string ShortCategoryLabel(CardDesignCategory category) => category switch
    {
        CardDesignCategory.Standard => "Standard",
        CardDesignCategory.HolidaySpecial => "Holiday",
        CardDesignCategory.PokemonType => "Pokémon Type",
        _ => "Other"
    };
}
