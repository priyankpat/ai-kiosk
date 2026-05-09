using System;

/// <summary>
/// Interface for inference service implementations (real DLL or mock).
/// Enables dependency injection to swap between InferenceService and MockInferenceService.
/// </summary>
public interface IInferenceService
{
    /// <summary>
    /// Initialize the inference pipeline.
    /// </summary>
    bool Initialize(string configPath, int filterIndex = 0);

    /// <summary>
    /// Process a single frame: raw camera frame -> output frame.
    /// </summary>
    bool ProcessFrame(byte[] rawFrame);

    /// <summary>
    /// Switch to a different filter.
    /// </summary>
    bool SwitchFilter(int filterIndex);

    /// <summary>
    /// Capture and process a high-quality still image.
    /// </summary>
    bool CaptureStill(string outputPath);

    /// <summary>
    /// Get current pipeline status (FPS, memory, etc) as JSON.
    /// </summary>
    string GetStatus();

    /// <summary>
    /// Shutdown the pipeline and release resources.
    /// </summary>
    void Shutdown();

    /// <summary>
    /// Get output frame dimensions.
    /// </summary>
    (int width, int height) GetOutputDimensions();

    /// <summary>
    /// Get current filter index.
    /// </summary>
    int GetCurrentFilterIndex();

    /// <summary>
    /// Check if pipeline is initialized and ready.
    /// </summary>
    bool IsInitialized { get; }

    /// <summary>
    /// Event fired when a frame is processed.
    /// </summary>
    event Action<byte[]> OnFrameProcessed;

    /// <summary>
    /// Event fired on error.
    /// </summary>
    event Action<string> OnError;
}
