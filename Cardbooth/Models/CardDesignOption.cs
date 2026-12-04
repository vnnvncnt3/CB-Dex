using System.Globalization;

namespace Cardbooth.Models;

public static class CardDesignCategory
{
    public const string Standard = "standard";
    public const string PokemonType = "pokemon_type";
    public const string HolidaySpecial = "holiday_special";
}

public sealed record CardCategoryOption(
    string Id,
    string Name,
    int SortOrder = 1000,
    bool IsHolidayGated = false);

public sealed record CardDesignOption(
    string Id,
    string Name,
    string Category,
    string SwatchClass,
    string HeaderClass,
    string SoftSurfaceClass,
    string FrameClass,
    string IconBadgeClass,
    string? Description = null,
    bool IsActive = true,
    string? IconKey = null,
    int Hp = 240,
    string? CustomHeaderHex = null,
    string? CustomFrameHex = null,
    string? CustomSurfaceHex = null,
    string? CustomIconDataUrl = null)
{
    public string EffectiveIconKey => string.IsNullOrWhiteSpace(IconKey) ? Id : IconKey;

    public bool HasCustomColors => !string.IsNullOrWhiteSpace(CustomHeaderHex);

    public bool HasCustomIcon => !string.IsNullOrWhiteSpace(CustomIconDataUrl);

    public string HeaderStyle => HasCustomColors
        ? $"background-color: {CustomHeaderHex}; color: {CardColorUtils.ContrastTextHex(CustomHeaderHex!)};"
        : string.Empty;

    public string FrameStyle => !string.IsNullOrWhiteSpace(CustomFrameHex)
        ? $"background-color: {CustomFrameHex};"
        : (HasCustomColors ? $"background-color: {CardColorUtils.DeriveFrameHex(CustomHeaderHex!)};" : string.Empty);

    public string SurfaceStyle => !string.IsNullOrWhiteSpace(CustomSurfaceHex)
        ? $"background-color: {CustomSurfaceHex};"
        : (HasCustomColors ? $"background-color: {CardColorUtils.DeriveSoftSurfaceHex(CustomHeaderHex!)};" : string.Empty);

    public string SwatchStyle => HasCustomColors
        ? $"background-color: {CustomHeaderHex};"
        : string.Empty;

    public string IconBadgeStyle
    {
        get
        {
            if (HasCustomIcon)
            {
                return "background-color: rgba(255, 255, 255, 0.92); border: 1px solid rgba(10, 10, 10, 0.25);";
            }
            if (!HasCustomColors) return string.Empty;
            var isDark = CardColorUtils.IsDark(CustomHeaderHex!);
            return isDark
                ? "background-color: #0a0a0a; color: #ffffff; border: 1px solid rgba(255,255,255,0.8);"
                : $"background-color: {CustomHeaderHex}; color: #0a0a0a; border: 1px solid #ffffff;";
        }
    }
}

public static class CardColorUtils
{
    public static string NormalizeHex(string? raw, string fallback = "#3B82F6")
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        var clean = raw.Trim();
        if (!clean.StartsWith('#')) clean = "#" + clean;
        return clean.Length == 7 && int.TryParse(clean.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _)
            ? clean.ToUpperInvariant()
            : fallback;
    }

    public static bool IsDark(string hex)
    {
        var (r, g, b) = ParseRgb(hex);
        var luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
        return luminance < 0.54;
    }

    public static string ContrastTextHex(string hex) => IsDark(hex) ? "#FFFFFF" : "#0A0A0A";

    public static string DeriveSoftSurfaceHex(string hex)
    {
        var (r, g, b) = ParseRgb(hex);
        // Blend 16% color + 84% white for soft trading-card body surface
        var nr = (int)Math.Round((r * 0.16) + (255 * 0.84));
        var ng = (int)Math.Round((g * 0.16) + (255 * 0.84));
        var nb = (int)Math.Round((b * 0.16) + (255 * 0.84));
        return $"#{nr:X2}{ng:X2}{nb:X2}";
    }

    public static string DeriveFrameHex(string hex)
    {
        var (r, g, b) = ParseRgb(hex);
        // Mix slightly toward gold/neutral border or darker shade for outer card bezel
        var nr = (int)Math.Round(r * 0.82);
        var ng = (int)Math.Round(g * 0.82);
        var nb = (int)Math.Round(b * 0.82);
        return $"#{nr:X2}{ng:X2}{nb:X2}";
    }

    private static (int R, int G, int B) ParseRgb(string hex)
    {
        var norm = NormalizeHex(hex);
        var r = int.Parse(norm.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var g = int.Parse(norm.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var b = int.Parse(norm.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return (r, g, b);
    }
}

public sealed record CardDesignPalette(
    string Key,
    string Label,
    string SwatchHex,
    string SwatchClass,
    string HeaderClass,
    string SoftSurfaceClass,
    string FrameClass,
    string IconBadgeClass);

public sealed record CardDesignIconOption(string Key, string Label);

public static class CardDesignPalettes
{
    public const string CustomKey = "custom";

    public static readonly IReadOnlyList<CardDesignPalette> All =
    [
        new("classic", "Classic Black", "#0A0A0A", "bg-neutral-950", "bg-neutral-950 text-white", "bg-neutral-100", "bg-neutral-400", "bg-neutral-950 text-white border border-white/80"),
        new("colorless", "Silver White", "#B8B8C0", "bg-type-colorless", "bg-type-colorless text-neutral-950", "bg-type-colorless-soft", "bg-neutral-300", "bg-type-colorless text-neutral-950 border border-white"),
        new("fire", "Fire Red", "#EF5B3C", "bg-type-fire", "bg-type-fire text-neutral-950", "bg-type-fire-soft", "bg-accent", "bg-type-fire text-neutral-950 border border-white"),
        new("water", "Water Blue", "#3B9AE1", "bg-type-water", "bg-type-water text-neutral-950", "bg-type-water-soft", "bg-accent", "bg-type-water text-neutral-950 border border-white"),
        new("lightning", "Lightning Gold", "#F5C518", "bg-type-lightning", "bg-type-lightning text-neutral-950", "bg-type-lightning-soft", "bg-accent", "bg-type-lightning text-neutral-950 border border-white"),
        new("grass", "Grass Green", "#5FB04A", "bg-type-grass", "bg-type-grass text-neutral-950", "bg-type-grass-soft", "bg-accent", "bg-type-grass text-neutral-950 border border-white"),
        new("psychic", "Psychic Violet", "#8E4FC4", "bg-type-psychic", "bg-type-psychic text-white", "bg-type-psychic-soft", "bg-accent", "bg-type-psychic text-neutral-950 border border-white"),
        new("fairy", "Fairy Rose", "#EE7FB6", "bg-type-fairy", "bg-type-fairy text-neutral-950", "bg-type-fairy-soft", "bg-accent", "bg-type-fairy text-neutral-950 border border-white"),
        new("fighting", "Fighting Bronze", "#C2703A", "bg-type-fighting", "bg-type-fighting text-neutral-950", "bg-type-fighting-soft", "bg-accent", "bg-type-fighting text-neutral-950 border border-white"),
        new("darkness", "Darkness Obsidian", "#3F3F46", "bg-type-darkness", "bg-type-darkness text-white", "bg-type-darkness-soft", "bg-neutral-400", "bg-neutral-950 text-white border border-white/80"),
        new("metal", "Metal Steel", "#8A97A6", "bg-type-metal", "bg-type-metal text-neutral-950", "bg-type-metal-soft", "bg-neutral-400", "bg-type-metal text-neutral-950 border border-white"),
        new("ice", "Ice Frost", "#7FD3E8", "bg-type-ice", "bg-type-ice text-neutral-950", "bg-type-ice-soft", "bg-accent", "bg-type-ice text-neutral-950 border border-white"),
        new("holiday-red", "Holiday Crimson", "#C8102E", "bg-holiday-red", "bg-holiday-red text-white", "bg-type-fire-soft", "bg-holiday-gold", "bg-neutral-950 text-white border border-white/80"),
        new("holiday-green", "Holiday Emerald", "#1E7A4D", "bg-holiday-green", "bg-holiday-green text-white", "bg-type-grass-soft", "bg-holiday-gold", "bg-neutral-950 text-white border border-white/80"),
        new("holiday-gold", "Holiday Gold", "#F2B84B", "bg-holiday-gold", "bg-holiday-gold text-neutral-950", "bg-type-lightning-soft", "bg-holiday-red", "bg-neutral-950 text-white border border-white/80"),
        new("holiday-ice", "Holiday Frost", "#7FD3E8", "bg-type-ice", "bg-type-ice text-neutral-950", "bg-type-ice-soft", "bg-neutral-300", "bg-neutral-950 text-white border border-white/80"),
    ];

    public static CardDesignPalette FindByKey(string? key) =>
        All.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)) ?? All[0];

    public static string InferPaletteKey(CardDesignOption option)
    {
        if (option.HasCustomColors) return CustomKey;
        return All.FirstOrDefault(p =>
            string.Equals(p.HeaderClass, option.HeaderClass, StringComparison.Ordinal) &&
            string.Equals(p.FrameClass, option.FrameClass, StringComparison.Ordinal))?.Key
            ?? "classic";
    }
}

public static class CardDesignIconOptions
{
    public static readonly IReadOnlyList<CardDesignIconOption> All =
    [
        new("classic", "Camera (Default)"),
        new("colorless", "Star / Colorless"),
        new("fire", "Fire"),
        new("water", "Water"),
        new("lightning", "Lightning"),
        new("grass", "Grass"),
        new("psychic", "Psychic"),
        new("fairy", "Fairy"),
        new("fighting", "Fighting"),
        new("darkness", "Darkness"),
        new("metal", "Metal"),
        new("ice", "Ice"),
        new("holiday-red", "Santa (Holiday)"),
        new("holiday-green", "Tree (Holiday)"),
        new("holiday-gold", "Gold Star (Holiday)"),
        new("holiday-ice", "Snowflake (Holiday)")
    ];
}

public static class CardDesigns
{
    public const string DefaultId = "classic";

    public static readonly IReadOnlyList<CardCategoryOption> DefaultCategories =
    [
        new(CardDesignCategory.Standard, "Standard Themes", 10, false),
        new(CardDesignCategory.HolidaySpecial, "Holiday Special (Christmas)", 20, true),
        new(CardDesignCategory.PokemonType, "Pokémon Type Themes", 30, false)
    ];

    public static readonly IReadOnlyList<CardDesignOption> All =
    [
        new("classic", "Classic CB-Dex", CardDesignCategory.Standard,
            "bg-neutral-950", "bg-neutral-950 text-white", "bg-neutral-100", "bg-neutral-400",
            "bg-neutral-950 text-white border border-white/80",
            "Clean neutral frame with signature black header."),
        new("colorless", "Colorless", CardDesignCategory.Standard,
            "bg-type-colorless", "bg-type-colorless text-neutral-950", "bg-type-colorless-soft", "bg-neutral-300",
            "bg-type-colorless text-neutral-950 border border-white",
            "Minimal silver-white trading card styling."),

        new("holiday-red", "Jolly Red", CardDesignCategory.HolidaySpecial,
            "bg-holiday-red", "bg-holiday-red text-white", "bg-type-fire-soft", "bg-holiday-gold",
            "bg-neutral-950 text-white border border-white/80",
            "Festive Christmas crimson frame."),
        new("holiday-green", "Festive Green", CardDesignCategory.HolidaySpecial,
            "bg-holiday-green", "bg-holiday-green text-white", "bg-type-grass-soft", "bg-holiday-gold",
            "bg-neutral-950 text-white border border-white/80",
            "Evergreen holiday card edition."),
        new("holiday-gold", "Holiday Gold", CardDesignCategory.HolidaySpecial,
            "bg-holiday-gold", "bg-holiday-gold text-neutral-950", "bg-type-lightning-soft", "bg-holiday-red",
            "bg-neutral-950 text-white border border-white/80",
            "Warm seasonal gold accent frame."),
        new("holiday-ice", "Winter Frost", CardDesignCategory.HolidaySpecial,
            "bg-type-ice", "bg-type-ice text-neutral-950", "bg-type-ice-soft", "bg-neutral-300",
            "bg-neutral-950 text-white border border-white/80",
            "Crisp snow-inspired holiday edition."),

        new("fire", "Fire", CardDesignCategory.PokemonType,
            "bg-type-fire", "bg-type-fire text-neutral-950", "bg-type-fire-soft", "bg-accent",
            "bg-type-fire text-neutral-950 border border-white"),
        new("water", "Water", CardDesignCategory.PokemonType,
            "bg-type-water", "bg-type-water text-neutral-950", "bg-type-water-soft", "bg-accent",
            "bg-type-water text-neutral-950 border border-white"),
        new("lightning", "Lightning", CardDesignCategory.PokemonType,
            "bg-type-lightning", "bg-type-lightning text-neutral-950", "bg-type-lightning-soft", "bg-accent",
            "bg-type-lightning text-neutral-950 border border-white"),
        new("grass", "Grass", CardDesignCategory.PokemonType,
            "bg-type-grass", "bg-type-grass text-neutral-950", "bg-type-grass-soft", "bg-accent",
            "bg-type-grass text-neutral-950 border border-white"),
        new("psychic", "Psychic", CardDesignCategory.PokemonType,
            "bg-type-psychic", "bg-type-psychic text-white", "bg-type-psychic-soft", "bg-accent",
            "bg-type-psychic text-neutral-950 border border-white"),
        new("fairy", "Fairy", CardDesignCategory.PokemonType,
            "bg-type-fairy", "bg-type-fairy text-neutral-950", "bg-type-fairy-soft", "bg-accent",
            "bg-type-fairy text-neutral-950 border border-white"),
        new("fighting", "Fighting", CardDesignCategory.PokemonType,
            "bg-type-fighting", "bg-type-fighting text-neutral-950", "bg-type-fighting-soft", "bg-accent",
            "bg-type-fighting text-neutral-950 border border-white"),
        new("darkness", "Darkness", CardDesignCategory.PokemonType,
            "bg-type-darkness", "bg-type-darkness text-white", "bg-type-darkness-soft", "bg-neutral-400",
            "bg-neutral-950 text-white border border-white/80"),
        new("metal", "Metal", CardDesignCategory.PokemonType,
            "bg-type-metal", "bg-type-metal text-neutral-950", "bg-type-metal-soft", "bg-neutral-400",
            "bg-type-metal text-neutral-950 border border-white"),
        new("ice", "Ice", CardDesignCategory.PokemonType,
            "bg-type-ice", "bg-type-ice text-neutral-950", "bg-type-ice-soft", "bg-accent",
            "bg-type-ice text-neutral-950 border border-white")
    ];

    public static string CategoryLabel(string category) =>
        DefaultCategories.FirstOrDefault(c => string.Equals(c.Id, category, StringComparison.OrdinalIgnoreCase))?.Name
        ?? category;

    public static CardDesignOption? FindById(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : All.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));

    public static string GetDisplayName(string? id) =>
        FindById(id)?.Name ?? (string.IsNullOrWhiteSpace(id) ? "Unknown" : id);
}
