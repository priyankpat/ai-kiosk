using System.Collections.Generic;

/// <summary>
/// Configuration for stickers available in a given filter.
/// Defines constraints, allowed categories, and defaults per filter.
/// </summary>
[System.Serializable]
public class FilterConfig
{
    public int filterId;                               // Which filter (index in FilterManager)
    public string filterName;                          // Filter name (e.g., "Dreamy")

    public int maxStickers;                            // Maximum stickers allowed on this filter
    public List<string> allowedCategories;             // Allowed sticker categories (null = all)
    public List<string> defaultStickerIds;             // Recommended stickers for this filter

    // Filter-specific sticker behavior
    public bool allowFaceTracking;
    public bool allowHandTracking;
    public bool allowScreenPosition;
    public bool allowPhysics;
    public bool allowAnimations;

    public FilterConfig()
    {
        maxStickers = 8;
        allowedCategories = new List<string>();
        defaultStickerIds = new List<string>();
        allowFaceTracking = true;
        allowHandTracking = true;
        allowScreenPosition = true;
        allowPhysics = true;
        allowAnimations = true;
    }

    public bool IsCategoryAllowed(string category)
    {
        if (allowedCategories == null || allowedCategories.Count == 0)
            return true;
        return allowedCategories.Contains(category);
    }

    public bool CanUsePlacementMode(PlacementMode mode)
    {
        return mode switch
        {
            PlacementMode.FaceTracking => allowFaceTracking,
            PlacementMode.HandTracking => allowHandTracking,
            PlacementMode.ScreenPosition => allowScreenPosition,
            PlacementMode.Physics => allowPhysics,
            _ => true
        };
    }

    public override string ToString()
    {
        return $"FilterConfig({filterName}, max={maxStickers} stickers)";
    }
}
