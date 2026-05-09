using UnityEngine;

/// <summary>
/// Result data from a photo booth capture.
/// Contains raw frame and AI-processed portrait.
/// </summary>
public class CaptureResult
{
    public string captureId;
    public Texture2D rawFrame;
    public Texture2D portraitFrame;
    public Texture2D compositeFrame;
    public CaptureMetadata metadata;

    public CaptureResult()
    {
        captureId = System.Guid.NewGuid().ToString().Substring(0, 8);
        metadata = new CaptureMetadata();
    }
}
