using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Metadata for a photo booth capture.
/// Stores timestamp, filter, sticker placements, and guest info.
/// </summary>
[System.Serializable]
public class CaptureMetadata
{
    public string captureId;
    public long timestamp;
    public string filterName;
    public int filterIndex;
    public List<StickerPlacementData> stickers = new List<StickerPlacementData>();

    public string guestName;
    public string guestEmail;
    public bool consentGiven;

    public CaptureMetadata()
    {
        captureId = System.Guid.NewGuid().ToString().Substring(0, 8);
        timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}

[System.Serializable]
public class StickerPlacementData
{
    public string stickerId;
    public float posX, posY;
    public float scale;
    public float rotation;
}
