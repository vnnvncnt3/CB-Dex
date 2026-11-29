namespace Cardbooth.Client.Models;

public enum CardDesignCategory
{
    Standard,
    PokemonType,
    HolidaySpecial
}

public sealed record CardDesignOption(
    string Id,
    string Name,
    CardDesignCategory Category,
    string SwatchClass,
    string HeaderClass,
    string SoftSurfaceClass,
    string FrameClass,
    string IconBadgeClass,
    string? Description = null);

/// <summary>
/// Fixed Tier 1/2 card design catalog. Stored in one place so Tier 3 can swap to database cards cleanly.
/// Full Tailwind utility strings are written explicitly so Tailwind CSS scans and preserves every class.
/// </summary>
public static class CardDesigns
{
    public const string DefaultId = "classic";

    public static readonly IReadOnlyList<CardDesignOption> All =
    [
        // Standard themes (white icon on black Classic; black icon on silver Colorless)
        new("classic", "Classic CB-Dex", CardDesignCategory.Standard,
            "bg-neutral-950", "bg-neutral-950 text-white", "bg-neutral-100", "bg-neutral-400",
            "bg-neutral-950 text-white border border-white/80",
            "Clean neutral frame with signature black header."),
        new("colorless", "Colorless", CardDesignCategory.Standard,
            "bg-type-colorless", "bg-type-colorless text-neutral-950", "bg-type-colorless-soft", "bg-neutral-300",
            "bg-type-colorless text-neutral-950 border border-white",
            "Minimal silver-white trading card styling."),

        // Holiday Special category (dark circular badge so yellow/red/green/ice Christmas logos stay high contrast)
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

        // Pokémon Type themes (black icon by default; white icon on dark Darkness)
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

    public static string CategoryLabel(CardDesignCategory category) => category switch
    {
        CardDesignCategory.Standard => "Standard Themes",
        CardDesignCategory.HolidaySpecial => "Holiday Special (Christmas)",
        CardDesignCategory.PokemonType => "Pokémon Type Themes",
        _ => "Other"
    };

    public static CardDesignOption? FindById(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : All.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));

    public static string GetDisplayName(string? id) =>
        FindById(id)?.Name ?? (string.IsNullOrWhiteSpace(id) ? "Unknown" : id);
}
