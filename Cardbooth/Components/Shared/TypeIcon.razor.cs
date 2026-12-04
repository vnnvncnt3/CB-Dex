using Microsoft.AspNetCore.Components;

namespace Cardbooth.Components.Shared;

public partial class TypeIcon
{
    [Parameter, EditorRequired] public string DesignId { get; set; } = string.Empty;
    [Parameter] public string? IconKey { get; set; }
    [Parameter] public string? CustomIconUrl { get; set; }
    [Parameter] public string Size { get; set; } = "md";

    private bool HasCustomImage => !string.IsNullOrWhiteSpace(CustomIconUrl);

    private string NormalizedId =>
        (string.IsNullOrWhiteSpace(IconKey) ? DesignId : IconKey).Trim().ToLowerInvariant();

    private string ImageSizeClass => Size switch
    {
        "xs" => "h-3 w-3",
        "sm" => "h-4 w-4",
        "lg" => "h-6 w-6",
        _ => "h-4 w-4"
    };

    private bool IsEmoji => NormalizedId is "holiday-red" or "holiday-green" or "holiday-gold" or "holiday-ice";

    private string Emoji => NormalizedId switch
    {
        "holiday-red" => "🎅",
        "holiday-green" => "🎄",
        "holiday-gold" => "⭐",
        "holiday-ice" => "❄️",
        _ => "🎄"
    };

    private string EmojiSizeClass => Size switch
    {
        "xs" => "text-[9px]",
        "sm" => "text-[11px]",
        "lg" => "text-base",
        _ => "text-xs"
    };

    private string SvgSizeClass => Size switch
    {
        "xs" => "h-2.5 w-2.5",
        "sm" => "h-3 w-3",
        "lg" => "h-4 w-4",
        _ => "h-3.5 w-3.5"
    };
}
