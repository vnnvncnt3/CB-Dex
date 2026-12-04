using System.ComponentModel.DataAnnotations;

namespace Cardbooth.Models;

public class CardDesignFormModel
{
    public string? EditingId { get; set; }

    [Required(ErrorMessage = "Please enter a template name.")]
    [StringLength(40, ErrorMessage = "Template name cannot exceed 40 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = CardDesignCategory.PokemonType;

    [Required]
    public string PaletteKey { get; set; } = "fire";

    public string CustomHeaderHex { get; set; } = "#4A6FB5";
    public string CustomFrameHex { get; set; } = "#3B5998";
    public string CustomSurfaceHex { get; set; } = "#E6ECF7";

    [Required]
    public string IconKey { get; set; } = "fire";

    public string? CustomIconDataUrl { get; set; }

    [Range(60, 999, ErrorMessage = "HP must be between 60 and 999.")]
    public int Hp { get; set; } = 240;

    [StringLength(160, ErrorMessage = "Description cannot exceed 160 characters.")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsCustomPalette => string.Equals(PaletteKey, CardDesignPalettes.CustomKey, StringComparison.OrdinalIgnoreCase);

    public CardDesignOption ToCardDesignOption(string resolvedId)
    {
        if (IsCustomPalette)
        {
            var headerHex = CardColorUtils.NormalizeHex(CustomHeaderHex, "#4A6FB5");
            var frameHex = CardColorUtils.NormalizeHex(CustomFrameHex, CardColorUtils.DeriveFrameHex(headerHex));
            var surfaceHex = CardColorUtils.NormalizeHex(CustomSurfaceHex, CardColorUtils.DeriveSoftSurfaceHex(headerHex));
            return new CardDesignOption(
                Id: resolvedId,
                Name: Name.Trim(),
                Category: Category,
                SwatchClass: "bg-neutral-500",
                HeaderClass: "text-neutral-950",
                SoftSurfaceClass: "bg-neutral-100",
                FrameClass: "bg-neutral-400",
                IconBadgeClass: "border border-white/80",
                Description: string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                IsActive: IsActive,
                IconKey: IconKey,
                Hp: Hp,
                CustomHeaderHex: headerHex,
                CustomFrameHex: frameHex,
                CustomSurfaceHex: surfaceHex,
                CustomIconDataUrl: CustomIconDataUrl);
        }

        var palette = CardDesignPalettes.FindByKey(PaletteKey);
        return new CardDesignOption(
            Id: resolvedId,
            Name: Name.Trim(),
            Category: Category,
            SwatchClass: palette.SwatchClass,
            HeaderClass: palette.HeaderClass,
            SoftSurfaceClass: palette.SoftSurfaceClass,
            FrameClass: palette.FrameClass,
            IconBadgeClass: palette.IconBadgeClass,
            Description: string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            IsActive: IsActive,
            IconKey: IconKey,
            Hp: Hp,
            CustomIconDataUrl: CustomIconDataUrl);
    }

    public static CardDesignFormModel FromExisting(CardDesignOption option)
    {
        var paletteKey = CardDesignPalettes.InferPaletteKey(option);
        var headerHex = option.CustomHeaderHex ?? CardDesignPalettes.FindByKey(paletteKey).SwatchHex;
        return new CardDesignFormModel
        {
            EditingId = option.Id,
            Name = option.Name,
            Category = option.Category,
            PaletteKey = paletteKey,
            CustomHeaderHex = headerHex,
            CustomFrameHex = option.CustomFrameHex ?? CardColorUtils.DeriveFrameHex(headerHex),
            CustomSurfaceHex = option.CustomSurfaceHex ?? CardColorUtils.DeriveSoftSurfaceHex(headerHex),
            IconKey = option.EffectiveIconKey,
            CustomIconDataUrl = option.CustomIconDataUrl,
            Hp = option.Hp,
            Description = option.Description,
            IsActive = option.IsActive
        };
    }
}
