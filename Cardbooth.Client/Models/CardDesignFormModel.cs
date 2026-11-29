using System.ComponentModel.DataAnnotations;

namespace Cardbooth.Client.Models;

public class CardDesignFormModel
{
    public string? EditingId { get; set; }

    [Required(ErrorMessage = "Please enter a template name.")]
    [StringLength(40, ErrorMessage = "Template name cannot exceed 40 characters.")]
    public string Name { get; set; } = string.Empty;

    public CardDesignCategory Category { get; set; } = CardDesignCategory.PokemonType;

    [Required]
    public string PaletteKey { get; set; } = "fire";

    [Required]
    public string IconKey { get; set; } = "fire";

    [Range(60, 999, ErrorMessage = "HP must be between 60 and 999.")]
    public int Hp { get; set; } = 240;

    [StringLength(160, ErrorMessage = "Description cannot exceed 160 characters.")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public CardDesignOption ToCardDesignOption(string resolvedId)
    {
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
            Hp: Hp);
    }

    public static CardDesignFormModel FromExisting(CardDesignOption option) => new()
    {
        EditingId = option.Id,
        Name = option.Name,
        Category = option.Category,
        PaletteKey = CardDesignPalettes.InferPaletteKey(option),
        IconKey = option.EffectiveIconKey,
        Hp = option.Hp,
        Description = option.Description,
        IsActive = option.IsActive
    };
}
