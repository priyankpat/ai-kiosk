using System;

/// <summary>
/// Interface for landmark detection service (face/hand keypoints).
/// Enables dependency injection to swap between real MediaPipe and mock implementations.
/// </summary>
public interface ILandmarkService
{
    /// <summary>
    /// Enable or disable landmark detection.
    /// </summary>
    int EnableDetection(bool enable);

    /// <summary>
    /// Load landmark detection models from directory.
    /// </summary>
    int LoadModels(string modelDir);

    /// <summary>
    /// Get face and hand landmarks for a raw frame.
    /// </summary>
    LandmarkDetectionResult GetFaceAndHands(byte[] rawFrameBuffer);

    /// <summary>
    /// Get diagnostic statistics as JSON.
    /// </summary>
    string GetStats();

    /// <summary>
    /// Event fired when landmarks are detected.
    /// </summary>
    event Action<LandmarkDetectionResult> OnLandmarksDetected;
}
