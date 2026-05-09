using System;
using UnityEngine;

/// <summary>
/// Mock landmark detection service that returns fixed face/hand positions.
/// Used for testing sticker placement without MediaPipe.
/// </summary>
public class MockLandmarkService : ILandmarkService
{
    private bool detectionEnabled = false;
    private uint frameCounter = 0;
    private Vector2 mockFacePosition = new Vector2(0.5f, 0.5f);  // Center by default

    public event Action<LandmarkDetectionResult> OnLandmarksDetected;

    public int EnableDetection(bool enable)
    {
        detectionEnabled = enable;
        return (int)LandmarkDetectionError.SUCCESS;
    }

    public int LoadModels(string modelDir)
    {
        Debug.Log("Mock: Landmark models 'loaded'");
        return (int)LandmarkDetectionError.SUCCESS;
    }

    public LandmarkDetectionResult GetFaceAndHands(byte[] rawFrameBuffer)
    {
        var result = new LandmarkDetectionResult();

        if (!detectionEnabled)
        {
            result.detection_enabled = 0;
            return result;
        }

        result.detection_enabled = 1;
        result.frame_number = frameCounter++;
        result.total_detection_ms = 15;
        result.preprocessing_ms = 5;

        // Face detection
        result.face_detected = 1;
        result.face_data.num_faces = 1;
        result.face_data.frame_number = frameCounter;
        result.face_data.detection_ms = 15;
        result.face_data.confidence[0] = 0.95f;

        // Populate key landmarks (468 total, but we'll just set important ones)
        PopulateFaceLandmarks(result.face_data.landmarks, mockFacePosition);

        // Hand detection (mock: no hands for now)
        result.hands_detected = 0;
        result.hand_data.num_hands = 0;

        OnLandmarksDetected?.Invoke(result);
        return result;
    }

    public string GetStats()
    {
        return "{\"status\":\"mock\",\"frames_processed\":" + frameCounter + "}";
    }

    /// <summary>
    /// Populate face landmarks array with a resting face layout.
    /// Key landmarks: nose tip, eyes, mouth, forehead, ears.
    /// </summary>
    private void PopulateFaceLandmarks(float[] landmarks, Vector2 faceCenter)
    {
        // Initialize to zeros
        for (int i = 0; i < landmarks.Length; i++)
        {
            landmarks[i] = 0.5f;
        }

        // MediaPipe Face Mesh landmark indices (approximate)
        // Face center at faceCenter (normalized 0-1)

        const float faceRadius = 0.15f;

        // Index 30: nose tip (center-bottom)
        int idx = 30 * 3;
        landmarks[idx] = faceCenter.x;
        landmarks[idx + 1] = faceCenter.y + 0.05f;  // Slightly below center
        landmarks[idx + 2] = 0.5f;

        // Index 33: left eye center
        idx = 33 * 3;
        landmarks[idx] = faceCenter.x - faceRadius;
        landmarks[idx + 1] = faceCenter.y - 0.05f;
        landmarks[idx + 2] = 0.5f;

        // Index 263: right eye center (approximate, real is 362)
        idx = 362 * 3;
        landmarks[idx] = faceCenter.x + faceRadius;
        landmarks[idx + 1] = faceCenter.y - 0.05f;
        landmarks[idx + 2] = 0.5f;

        // Index 152: mouth center
        idx = 152 * 3;
        landmarks[idx] = faceCenter.x;
        landmarks[idx + 1] = faceCenter.y + 0.12f;
        landmarks[idx + 2] = 0.5f;

        // Index 10: forehead center
        idx = 10 * 3;
        landmarks[idx] = faceCenter.x;
        landmarks[idx + 1] = faceCenter.y - 0.15f;
        landmarks[idx + 2] = 0.5f;

        // Index 234: left ear
        idx = 234 * 3;
        landmarks[idx] = faceCenter.x - 0.35f;
        landmarks[idx + 1] = faceCenter.y;
        landmarks[idx + 2] = 0.5f;

        // Index 454: right ear
        idx = 454 * 3;
        landmarks[idx] = faceCenter.x + 0.35f;
        landmarks[idx + 1] = faceCenter.y;
        landmarks[idx + 2] = 0.5f;

        // Fill rest of the 468 landmarks with a basic face mesh outline
        // This is a simplified version - real MediaPipe has 468 specific points
        for (int i = 0; i < 468; i++)
        {
            idx = i * 3;
            if (landmarks[idx] < 0.4f)  // Not yet set
            {
                // Distribute around face
                float angle = (i / 468f) * Mathf.PI * 2f;
                float r = faceRadius * (0.5f + 0.5f * Mathf.Sin(i * 0.1f));
                landmarks[idx] = faceCenter.x + r * Mathf.Cos(angle);
                landmarks[idx + 1] = faceCenter.y + r * Mathf.Sin(angle);
                landmarks[idx + 2] = 0.5f;

                // Clamp to [0, 1]
                landmarks[idx] = Mathf.Clamp01(landmarks[idx]);
                landmarks[idx + 1] = Mathf.Clamp01(landmarks[idx + 1]);
            }
        }
    }

    /// <summary>
    /// Set the mock face position for testing (normalized 0-1).
    /// </summary>
    public void SetMockFacePosition(Vector2 position)
    {
        mockFacePosition = Vector2.ClampOne(position);
    }

    /// <summary>
    /// Get current mock face position.
    /// </summary>
    public Vector2 GetMockFacePosition()
    {
        return mockFacePosition;
    }
}
