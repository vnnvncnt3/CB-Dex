namespace Cardbooth.Client.Models;

/// <summary>
/// App-wide toggleable settings. Tier 1 uses a singleton instance; Tier 2+ may persist to storage.
/// </summary>
public class SiteSettings
{
    /// <summary>
    /// When true, adds a festive holiday strip and prioritizes Christmas card designs.
    /// </summary>
    public bool ChristmasMode { get; set; } = true;
}
