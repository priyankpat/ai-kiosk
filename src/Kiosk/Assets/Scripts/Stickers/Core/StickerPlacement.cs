using UnityEngine;

/// <summary>
/// Represents a sticker instance placed on the canvas.
/// Tracks position, scale, rotation, and placement mode.
/// </summary>
[System.Serializable]
public class StickerPlacement
{
    public string id;                      // Unique instance ID
    public string stickerId;               // Reference to Sticker asset
    public PlacementMode placementMode;    // How it's positioned

    // Transform
    public Vector2 position;               // Normalized position (0-1 on canvas)
    public float scale;                    // Scale multiplier (1.0 = 100%)
    public float rotation;                 // Rotation in degrees (0-360)

    // Rendering
    public int sortingOrder;               // Canvas sorting order (higher = on top)
    public float alpha;                    // Opacity (0-1)

    // Tracking (for FaceTracking/HandTracking modes)
    public int landmarkIndex;              // Which face/hand landmark to track (-1 = none)
    public Vector2 landmarkOffset;         // Offset from landmark

    // Physics (for Physics mode)
    public Vector2 velocity;               // Current velocity for physics simulation
    public bool useGravity;                // Apply gravity

    // State
    public bool isSelected;                // Currently selected in editor
    public bool isVisible;                 // Should render

    public StickerPlacement()
    {
        position = Vector2.zero;
        scale = 1.0f;
        rotation = 0f;
        sortingOrder = 0;
        alpha = 1.0f;
        landmarkIndex = -1;
        landmarkOffset = Vector2.zero;
        velocity = Vector2.zero;
        useGravity = false;
        isSelected = false;
        isVisible = true;
    }

    public StickerPlacement Clone()
    {
        return new StickerPlacement
        {
            id = this.id,
            stickerId = this.stickerId,
            placementMode = this.placementMode,
            position = this.position,
            scale = this.scale,
            rotation = this.rotation,
            sortingOrder = this.sortingOrder,
            alpha = this.alpha,
            landmarkIndex = this.landmarkIndex,
            landmarkOffset = this.landmarkOffset,
            velocity = this.velocity,
            useGravity = this.useGravity,
            isSelected = this.isSelected,
            isVisible = this.isVisible
        };
    }

    public override string ToString()
    {
        return $"StickerPlacement({id}, {stickerId}, mode={placementMode}, pos={position}, scale={scale})";
    }
}
