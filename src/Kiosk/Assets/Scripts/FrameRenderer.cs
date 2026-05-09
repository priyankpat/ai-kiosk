using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles rendering of processed frames from the inference engine.
/// Converts raw byte arrays to textures and displays them on screen.
/// </summary>
public class FrameRenderer : MonoBehaviour
{
    [SerializeField] private RawImage displayImage;
    [SerializeField] private TextureFormat textureFormat = TextureFormat.RGB24;

    private Texture2D frameTexture;
    private int frameWidth = 512;
    private int frameHeight = 512;
    private bool needsTextureUpdate = false;
    private byte[] currentFrameData;

    private void Awake()
    {
        // Create texture for frame display
        frameTexture = new Texture2D(frameWidth, frameHeight, textureFormat, false);
        frameTexture.filterMode = FilterMode.Point;  // Pixel-perfect display
        frameTexture.wrapMode = TextureWrapMode.Clamp;

        if (displayImage != null)
        {
            displayImage.texture = frameTexture;
        }

        // Subscribe to inference service (from ServiceLocator or singleton)
        IInferenceService inferenceService = ServiceLocator.Get<IInferenceService>();
        if (inferenceService == null)
        {
            // Fallback to singleton if ServiceLocator not initialized yet
            inferenceService = InferenceService.Instance;
        }

        if (inferenceService != null)
        {
            inferenceService.OnFrameProcessed += OnFrameProcessed;
        }
    }

    private void OnDestroy()
    {
        // Unsubscribe
        IInferenceService inferenceService = ServiceLocator.Get<IInferenceService>();
        if (inferenceService == null && InferenceService.Instance != null)
        {
            inferenceService = InferenceService.Instance;
        }

        if (inferenceService != null)
        {
            inferenceService.OnFrameProcessed -= OnFrameProcessed;
        }

        // Clean up texture
        if (frameTexture != null)
        {
            Destroy(frameTexture);
        }
    }

    /// <summary>
    /// Called when inference service has a new processed frame.
    /// </summary>
    private void OnFrameProcessed(byte[] frameData)
    {
        currentFrameData = frameData;
        needsTextureUpdate = true;
    }

    private void LateUpdate()
    {
        // Update texture on the render thread
        if (needsTextureUpdate && currentFrameData != null)
        {
            UpdateFrameTexture(currentFrameData);
            needsTextureUpdate = false;
        }
    }

    /// <summary>
    /// Update the display texture with new frame data.
    /// </summary>
    private void UpdateFrameTexture(byte[] frameData)
    {
        if (frameTexture == null || frameData.Length == 0)
        {
            return;
        }

        // Load frame data into texture
        // Data is expected to be RGB24 (3 bytes per pixel, row-major)
        frameTexture.LoadRawTextureData(frameData);
        frameTexture.Apply(false);  // Don't generate mipmaps

        // Update display
        if (displayImage != null)
        {
            displayImage.texture = frameTexture;
        }
    }

    /// <summary>
    /// Get the current display texture (for custom rendering).
    /// </summary>
    public Texture2D GetFrameTexture()
    {
        return frameTexture;
    }

    /// <summary>
    /// Manually set frame data (for testing without camera).
    /// </summary>
    public void SetFrameData(byte[] data)
    {
        OnFrameProcessed(data);
    }
}
