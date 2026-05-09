using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Represents a sticker asset: metadata, texture, and properties.
/// </summary>
[System.Serializable]
public class Sticker
{
    public string id;                    // Unique identifier (e.g., "sticker-heart-01")
    public string name;                  // Display name (e.g., "Heart")
    public string category;              // Category (e.g., "love", "celebration", "emoji")
    public List<string> tags;            // Search tags (e.g., "heart", "love", "pink")

    public Sprite sprite;                // The actual image/sprite
    public int width;                    // Sprite width in pixels
    public int height;                   // Sprite height in pixels

    public float defaultScale;           // Default scale when placed (1.0 = 100% of sprite size)
    public bool flipX;                   // Flip horizontally by default
    public bool flipY;                   // Flip vertically by default

    public Dictionary<string, object> metadata;  // Custom data (animation params, etc.)

    public Sticker()
    {
        tags = new List<string>();
        metadata = new Dictionary<string, object>();
        defaultScale = 1.0f;
    }

    public bool HasTag(string tag)
    {
        return tags.Contains(tag);
    }

    public void AddTag(string tag)
    {
        if (!tags.Contains(tag))
            tags.Add(tag);
    }

    public override string ToString()
    {
        return $"Sticker({id}, {name}, {category})";
    }
}
