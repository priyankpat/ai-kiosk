using UnityEngine;
using System;

/// <summary>
/// Mock inference service that passes camera frames through unchanged.
/// Used for testing without TensorRT/CUDA hardware.
/// </summary>
public class MockInferenceService : MonoBehaviour, IInferenceService
{
    // Constants (must match real InferenceService)
    private const int RAW_FRAME_WIDTH = 640;
    private const int RAW_FRAME_HEIGHT = 480;
    private const int RAW_FRAME_CHANNELS = 3;

    private const int OUTPUT_FRAME_WIDTH = 512;
    private const int OUTPUT_FRAME_HEIGHT = 512;
    private const int OUTPUT_FRAME_CHANNELS = 3;
    private const int OUTPUT_FRAME_SIZE = OUTPUT_FRAME_WIDTH * OUTPUT_FRAME_HEIGHT * OUTPUT_FRAME_CHANNELS;

    // State
    private bool isInitialized = false;
    private int currentFilterIndex = 0;
    private byte[] outputFrameBuffer;

    [SerializeField] private int targetFPS = 30;
    private float frameTimer = 0f;

    // Events
    public event Action<byte[]> OnFrameProcessed;
    public event Action<string> OnError;

    public bool IsInitialized => isInitialized;

    private void OnDestroy()
    {
        Shutdown();
    }

    public bool Initialize(string configPath, int filterIndex = 0)
    {
        try
        {
            outputFrameBuffer = new byte[OUTPUT_FRAME_SIZE];
            currentFilterIndex = filterIndex;
            isInitialized = true;
            Debug.Log($"Mock inference service initialized with filter {filterIndex}");
            return true;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Mock initialization failed: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }

    public bool ProcessFrame(byte[] rawFrame)
    {
        if (!isInitialized || rawFrame == null)
        {
            return false;
        }

        try
        {
            // For mock: scale/crop the raw frame (640×480) to output size (512×512)
            // Simple approach: copy first 512 rows, first 512 columns (no GPU needed)
            ScaleFrameCPU(rawFrame, outputFrameBuffer);

            // Fire event with output frame
            OnFrameProcessed?.Invoke(outputFrameBuffer);
            return true;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Exception during frame processing: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }

    public bool SwitchFilter(int filterIndex)
    {
        if (!isInitialized)
        {
            return false;
        }

        try
        {
            currentFilterIndex = filterIndex;
            Debug.Log($"Mock: Switched to filter {filterIndex}");
            return true;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Exception during filter switch: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }

    public bool CaptureStill(string outputPath)
    {
        if (!isInitialized || outputFrameBuffer == null)
        {
            return false;
        }

        try
        {
            // Create a texture from output buffer and save as PNG
            Texture2D tex = new Texture2D(OUTPUT_FRAME_WIDTH, OUTPUT_FRAME_HEIGHT, TextureFormat.RGB24, false);
            tex.LoadRawTextureData(outputFrameBuffer);
            tex.Apply(false);

            byte[] bytes = tex.EncodeToPNG();
            System.IO.File.WriteAllBytes(outputPath, bytes);
            Destroy(tex);

            Debug.Log($"Mock: Captured still to {outputPath}");
            return true;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Exception during capture: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }

    public string GetStatus()
    {
        if (!isInitialized)
        {
            return "{\"status\":\"not_initialized\"}";
        }

        try
        {
            return $"{{\"status\":\"mock\",\"fps\":{targetFPS},\"filter\":{currentFilterIndex}}}";
        }
        catch
        {
            return "{\"status\":\"error\"}";
        }
    }

    public void Shutdown()
    {
        if (isInitialized)
        {
            isInitialized = false;
            outputFrameBuffer = null;
            Debug.Log("Mock inference service shut down");
        }
    }

    public (int width, int height) GetOutputDimensions()
    {
        return (OUTPUT_FRAME_WIDTH, OUTPUT_FRAME_HEIGHT);
    }

    public int GetCurrentFilterIndex()
    {
        return currentFilterIndex;
    }

    /// <summary>
    /// Scale raw 640×480 frame to 512×512 output (CPU, no GPU).
    /// Simple implementation: copy relevant pixels with basic resampling.
    /// </summary>
    private void ScaleFrameCPU(byte[] srcFrame, byte[] dstFrame)
    {
        // Source: 640×480 RGB24
        // Dest: 512×512 RGB24

        const int srcWidth = 640;
        const int srcHeight = 480;
        const int dstWidth = 512;
        const int dstHeight = 512;
        const int channels = 3;

        // Simple nearest-neighbor scaling
        for (int y = 0; y < dstHeight; y++)
        {
            for (int x = 0; x < dstWidth; x++)
            {
                // Map destination pixel to source pixel
                int srcX = (x * srcWidth) / dstWidth;
                int srcY = (y * srcHeight) / dstHeight;

                // Clamp to valid range
                srcX = Mathf.Min(srcX, srcWidth - 1);
                srcY = Mathf.Min(srcY, srcHeight - 1);

                // Copy pixel (3 bytes for RGB)
                int srcIdx = (srcY * srcWidth + srcX) * channels;
                int dstIdx = (y * dstWidth + x) * channels;

                if (srcIdx + 2 < srcFrame.Length && dstIdx + 2 < dstFrame.Length)
                {
                    dstFrame[dstIdx] = srcFrame[srcIdx];
                    dstFrame[dstIdx + 1] = srcFrame[srcIdx + 1];
                    dstFrame[dstIdx + 2] = srcFrame[srcIdx + 2];
                }
            }
        }
    }
}
