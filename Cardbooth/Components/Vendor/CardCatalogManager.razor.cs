using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Cardbooth.Components.Vendor;

public partial class CardCatalogManager : IDisposable
{
    private const long MaxUploadBytes = 2 * 1024 * 1024; // 2 MB raw before PNG resize

    private IReadOnlyList<CardDesignOption> _designs = [];
    private IReadOnlyList<CardCategoryOption> _categories = CardDesigns.DefaultCategories;
    private IReadOnlyDictionary<string, int> _usageCounts = new Dictionary<string, int>();
    private string? _categoryFilter;
    private string _searchQuery = string.Empty;
    private bool _isEditorOpen;
    private bool _isCategoryManagerOpen;
    private bool _saving;
    private bool _uploadingIcon;
    private bool _categoryBusy;
    private string? _pendingDeleteId;
    private string? _statusMessage;
    private string? _errorMessage;
    private string? _iconUploadError;
    private string _newCategoryName = string.Empty;
    private string? _editingCategoryId;
    private string _editingCategoryName = string.Empty;
    private CardDesignFormModel _editorModel = new();

    [Inject] private ICardCatalogService CardCatalog { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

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
            .Where(d => _categoryFilter is null || string.Equals(d.Category, _categoryFilter, StringComparison.OrdinalIgnoreCase))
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
        _categories = await CardCatalog.GetCategoriesAsync();
        _designs = await CardCatalog.GetAllAsync(includeInactive: true);
        _usageCounts = await CardCatalog.GetUsageCountsAsync();
    }

    private int GetUsageCount(string id) =>
        _usageCounts.TryGetValue(id, out var count) ? count : 0;

    private int GetCategoryDesignCount(string categoryId) =>
        _designs.Count(d => string.Equals(d.Category, categoryId, StringComparison.OrdinalIgnoreCase));

    private string CategoryDisplayName(string categoryId) =>
        CardCatalog.GetCategoryLabelSync(categoryId);

    private void SetCategoryFilter(string? categoryId)
    {
        _categoryFilter = categoryId;
    }

    // ===== Category CRUD =====
    private void ToggleCategoryManager()
    {
        _isCategoryManagerOpen = !_isCategoryManagerOpen;
        _editingCategoryId = null;
        _statusMessage = null;
        _errorMessage = null;
    }

    private void CloseCategoryManager()
    {
        _isCategoryManagerOpen = false;
        _editingCategoryId = null;
    }

    private async Task CreateCategoryAsync()
    {
        if (_categoryBusy) return;
        _categoryBusy = true;
        _statusMessage = null;
        _errorMessage = null;

        try
        {
            var result = await CardCatalog.CreateCategoryAsync(_newCategoryName);
            if (!result.Succeeded || result.Category is null)
            {
                _errorMessage = result.ErrorMessage ?? "Could not create category.";
                return;
            }

            _statusMessage = $"Added category \"{result.Category.Name}\".";
            _newCategoryName = string.Empty;
            await LoadCatalogAsync();
        }
        finally
        {
            _categoryBusy = false;
        }
    }

    private void BeginCategoryRename(CardCategoryOption cat)
    {
        _editingCategoryId = cat.Id;
        _editingCategoryName = cat.Name;
        _statusMessage = null;
        _errorMessage = null;
    }

    private void CancelCategoryRename()
    {
        _editingCategoryId = null;
        _editingCategoryName = string.Empty;
    }

    private async Task SaveCategoryRenameAsync(string id)
    {
        if (_categoryBusy) return;
        _categoryBusy = true;
        _statusMessage = null;
        _errorMessage = null;

        try
        {
            var result = await CardCatalog.UpdateCategoryAsync(id, _editingCategoryName);
            if (!result.Succeeded || result.Category is null)
            {
                _errorMessage = result.ErrorMessage ?? "Could not rename category.";
                return;
            }

            _editingCategoryId = null;
            _statusMessage = $"Renamed category to \"{result.Category.Name}\".";
            await LoadCatalogAsync();
        }
        finally
        {
            _categoryBusy = false;
        }
    }

    private async Task DeleteCategoryAsync(string id)
    {
        if (_categoryBusy) return;
        _categoryBusy = true;
        _statusMessage = null;
        _errorMessage = null;

        try
        {
            var result = await CardCatalog.DeleteCategoryAsync(id);
            if (!result.Succeeded)
            {
                _errorMessage = result.ErrorMessage ?? "Could not delete category.";
                return;
            }

            if (string.Equals(_categoryFilter, id, StringComparison.OrdinalIgnoreCase))
            {
                _categoryFilter = null;
            }
            _statusMessage = "Deleted category.";
            await LoadCatalogAsync();
        }
        finally
        {
            _categoryBusy = false;
        }
    }

    // ===== Card Design Editor =====
    private void OpenCreateEditor()
    {
        _statusMessage = null;
        _errorMessage = null;
        _iconUploadError = null;
        _pendingDeleteId = null;
        var defaultCategory = _categoryFilter
            ?? _categories.FirstOrDefault(c => string.Equals(c.Id, CardDesignCategory.PokemonType, StringComparison.OrdinalIgnoreCase))?.Id
            ?? _categories.FirstOrDefault()?.Id
            ?? CardDesignCategory.Standard;
        var isHoliday = string.Equals(defaultCategory, CardDesignCategory.HolidaySpecial, StringComparison.OrdinalIgnoreCase);

        _editorModel = new CardDesignFormModel
        {
            Category = defaultCategory,
            PaletteKey = isHoliday ? "holiday-red" : "fire",
            IconKey = isHoliday ? "holiday-red" : "fire",
            Hp = 240,
            IsActive = true
        };
        _isEditorOpen = true;
    }

    private void OpenEditEditor(CardDesignOption design)
    {
        _statusMessage = null;
        _errorMessage = null;
        _iconUploadError = null;
        _pendingDeleteId = null;
        _editorModel = CardDesignFormModel.FromExisting(design);
        _isEditorOpen = true;
    }

    private void CloseEditor() => _isEditorOpen = false;

    private void SelectPalette(string key) => _editorModel.PaletteKey = key;

    private void EnableCustomPalette()
    {
        if (!_editorModel.IsCustomPalette)
        {
            var baseHex = CardDesignPalettes.FindByKey(_editorModel.PaletteKey).SwatchHex;
            _editorModel.CustomHeaderHex = baseHex;
            _editorModel.CustomFrameHex = CardColorUtils.DeriveFrameHex(baseHex);
            _editorModel.CustomSurfaceHex = CardColorUtils.DeriveSoftSurfaceHex(baseHex);
            _editorModel.PaletteKey = CardDesignPalettes.CustomKey;
        }
    }

    private void OnCustomHeaderColorPicked(ChangeEventArgs args)
    {
        var hex = CardColorUtils.NormalizeHex(args.Value?.ToString(), _editorModel.CustomHeaderHex);
        _editorModel.PaletteKey = CardDesignPalettes.CustomKey;
        _editorModel.CustomHeaderHex = hex;
        _editorModel.CustomFrameHex = CardColorUtils.DeriveFrameHex(hex);
        _editorModel.CustomSurfaceHex = CardColorUtils.DeriveSoftSurfaceHex(hex);
    }

    private void OnCustomHeaderHexTyped(ChangeEventArgs args) => OnCustomHeaderColorPicked(args);

    private void OnCustomFrameColorPicked(ChangeEventArgs args)
    {
        _editorModel.PaletteKey = CardDesignPalettes.CustomKey;
        _editorModel.CustomFrameHex = CardColorUtils.NormalizeHex(args.Value?.ToString(), _editorModel.CustomFrameHex);
    }

    private void OnCustomFrameHexTyped(ChangeEventArgs args) => OnCustomFrameColorPicked(args);

    private void OnCustomSurfaceColorPicked(ChangeEventArgs args)
    {
        _editorModel.PaletteKey = CardDesignPalettes.CustomKey;
        _editorModel.CustomSurfaceHex = CardColorUtils.NormalizeHex(args.Value?.ToString(), _editorModel.CustomSurfaceHex);
    }

    private void OnCustomSurfaceHexTyped(ChangeEventArgs args) => OnCustomSurfaceColorPicked(args);

    private void ResetSurfaceAndFrameFromHeader()
    {
        var hex = CardColorUtils.NormalizeHex(_editorModel.CustomHeaderHex);
        _editorModel.CustomFrameHex = CardColorUtils.DeriveFrameHex(hex);
        _editorModel.CustomSurfaceHex = CardColorUtils.DeriveSoftSurfaceHex(hex);
    }

    private void SelectIcon(string key)
    {
        _editorModel.IconKey = key;
        _editorModel.CustomIconDataUrl = null;
        _iconUploadError = null;
    }

    private void ClearCustomIcon()
    {
        _editorModel.CustomIconDataUrl = null;
        _iconUploadError = null;
    }

    private async Task HandleLogoUploadAsync(InputFileChangeEventArgs args)
    {
        _iconUploadError = null;
        var file = args.File;
        if (file is null) return;

        var ext = Path.GetExtension(file.Name).ToLowerInvariant();
        var isSvg = ext == ".svg" || string.Equals(file.ContentType, "image/svg+xml", StringComparison.OrdinalIgnoreCase);
        var isPng = ext == ".png" || string.Equals(file.ContentType, "image/png", StringComparison.OrdinalIgnoreCase);

        if (!isSvg && !isPng)
        {
            _iconUploadError = "Please upload a .png or .svg image.";
            return;
        }

        if (file.Size > MaxUploadBytes)
        {
            _iconUploadError = "Image file is too large (max 2 MB).";
            return;
        }

        _uploadingIcon = true;
        try
        {
            await using var stream = file.OpenReadStream(MaxUploadBytes);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var bytes = ms.ToArray();

            if (isSvg)
            {
                if (bytes.Length > 150_000)
                {
                    _iconUploadError = "SVG file exceeds 150 KB.";
                    return;
                }
                _editorModel.CustomIconDataUrl = $"data:image/svg+xml;base64,{Convert.ToBase64String(bytes)}";
            }
            else
            {
                var rawDataUrl = $"data:image/png;base64,{Convert.ToBase64String(bytes)}";
                // Auto-fit oversized PNGs down to a crisp 96x96 transparent PNG so it always fits fixed badge size cleanly
                var resized = await JS.InvokeAsync<string>("cbdexResizeLogoImage", rawDataUrl, 96);
                if (resized.Length > 240_000)
                {
                    _iconUploadError = "Resized PNG is still too large. Please try a simpler logo.";
                    return;
                }
                _editorModel.CustomIconDataUrl = resized;
            }
        }
        catch (Exception)
        {
            _iconUploadError = "Could not process the selected image.";
        }
        finally
        {
            _uploadingIcon = false;
        }
    }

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
    private string CategoryFilterButtonClass(string? categoryId) =>
        string.Equals(categoryId, _categoryFilter, StringComparison.OrdinalIgnoreCase)
            ? "rounded-full bg-neutral-950 px-3 py-1 text-xs font-bold text-white"
            : "rounded-full border border-neutral-300 bg-neutral-50 px-3 py-1 text-xs font-semibold text-neutral-700 hover:bg-neutral-100";

    private static string CardContainerClass(bool isActive) => isActive
        ? "flex flex-col justify-between rounded-2xl border border-neutral-300 bg-white p-3.5 shadow-sm"
        : "flex flex-col justify-between rounded-2xl border border-dashed border-neutral-300 bg-neutral-50/80 p-3.5 opacity-80";

    private static string StatusBadgeClass(bool isActive) => isActive
        ? "rounded-full bg-type-grass-soft px-2 py-0.5 font-bold text-holiday-green"
        : "rounded-full bg-neutral-200 px-2 py-0.5 font-bold text-neutral-600";

    private static string CustomColorWheelClass(bool selected) => selected
        ? "flex h-9 w-9 cursor-pointer items-center justify-center rounded-full p-0.5 ring-2 ring-type-psychic ring-offset-2 transition-transform hover:scale-105"
        : "flex h-9 w-9 cursor-pointer items-center justify-center rounded-full p-0.5 transition-transform hover:scale-105";

    private static string SwatchCircleButtonClass(bool selected) => selected
        ? "h-8 w-8 rounded-full border border-black/15 ring-2 ring-type-psychic ring-offset-2 transition-transform hover:scale-105"
        : "h-8 w-8 rounded-full border border-black/15 transition-transform hover:scale-105";

    private static string IconButtonClass(bool selected) => selected
        ? "flex items-center justify-center rounded-lg border-2 border-neutral-950 bg-accent/20 p-1.5 ring-1 ring-accent"
        : "flex items-center justify-center rounded-lg border border-neutral-300 bg-white p-1.5 hover:bg-neutral-50";
}
