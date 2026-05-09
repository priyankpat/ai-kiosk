# C# Landmark Detection Integration Example

This document provides practical C# code examples for using the landmark detection system from InferenceEngine.dll.

## 1. P/Invoke Declarations

```csharp
using System;
using System.Runtime.InteropServices;

namespace AiGirl.Landmarks
{
    /// P/Invoke wrapper for landmark detection from InferenceEngine.dll
    public static class LandmarkDetectionApi
    {
        private const string DLL_NAME = "InferenceEngine.dll";

        // Control Functions
        [DllImport(DLL_NAME)]
        public static extern int EnableLandmarkDetection(int enable);

        [DllImport(DLL_NAME)]
        public static extern int LoadLandmarkModels([MarshalAs(UnmanagedType.LPStr)] string model_dir);

        [DllImport(DLL_NAME)]
        public static extern int UnloadLandmarkModels();

        [DllImport(DLL_NAME)]
        public static extern int SetLandmarkDetectionThreshold(float face_threshold, float hand_threshold);

        // Detection Functions
        [DllImport(DLL_NAME)]
        public static extern int GetFaceKeypoints(
            IntPtr raw_frame_buffer,
            ref FaceKeypoints face_output
        );

        [DllImport(DLL_NAME)]
        public static extern int GetHandKeypoints(
            IntPtr raw_frame_buffer,
            ref HandKeypoints hand_output,
            IntPtr hand_mask = default  // Optional
        );

        [DllImport(DLL_NAME)]
        public static extern int GetFaceAndHands(
            IntPtr raw_frame_buffer,
            ref LandmarkDetectionResult result
        );

        // Diagnostics
        [DllImport(DLL_NAME)]
        public static extern int GetLandmarkDetectionStats(
            [MarshalAs(UnmanagedType.LPStr)] string stats_buffer,
            int buffer_size
        );

        [DllImport(DLL_NAME)]
        [return: MarshalAs(UnmanagedType.LPStr)]
        public static extern string GetLandmarkDetectionLastError();
    }
}
```

## 2. Struct Marshaling

```csharp
namespace AiGirl.Landmarks
{
    // Error Codes
    public enum LandmarkDetectionError : int
    {
        Success = 0,
        Disabled = -1,
        ModelsNotLoaded = -2,
        CudaError = -3,
        InvalidBuffer = -4,
        FrameSizeMismatch = -5,
        Timeout = -6,
        OutOfMemory = -7
    }

    /// Face landmarks from MediaPipe Face Mesh (468 points)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct FaceKeypoints
    {
        /// Frame counter
        public uint FrameNumber;

        /// Number of detected faces (0-5)
        public int NumFaces;

        /// Detection latency in milliseconds
        public uint DetectionMs;

        /// Landmarks: 5 faces × 468 points × 3 coordinates
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5 * 468 * 3)]
        public float[] Landmarks;

        /// Confidence per face (0-1)
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
        public float[] Confidence;

        /// Eye state bitmask per face
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
        public byte[] EyeState;

        /// Total size: 28,156 bytes
        public static readonly int SizeInBytes = 28156;

        public FaceKeypoints()
        {
            FrameNumber = 0;
            NumFaces = 0;
            DetectionMs = 0;
            Landmarks = new float[5 * 468 * 3];
            Confidence = new float[5];
            EyeState = new byte[5];
        }
    }

    /// Hand landmarks from MediaPipe Hands (21 points per hand)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct HandKeypoints
    {
        /// Frame counter
        public uint FrameNumber;

        /// Number of detected hands (0, 1, or 2)
        public int NumHands;

        /// Detection latency
        public uint DetectionMs;

        /// Landmarks: 2 hands × 21 points × 3 coordinates
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2 * 21 * 3)]
        public float[] Landmarks;

        /// Confidence per hand
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public float[] Confidence;

        /// Hand type (0=right, 1=left)
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] HandType;

        /// Total size: 536 bytes
        public static readonly int SizeInBytes = 536;

        public HandKeypoints()
        {
            FrameNumber = 0;
            NumHands = 0;
            DetectionMs = 0;
            Landmarks = new float[2 * 21 * 3];
            Confidence = new float[2];
            HandType = new byte[2];
        }
    }

    /// Combined detection result
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct LandmarkDetectionResult
    {
        public FaceKeypoints FaceData;
        public HandKeypoints HandData;

        public uint FrameNumber;
        public byte DetectionEnabled;
        public byte FaceDetected;
        public byte HandsDetected;
        public byte Reserved;

        public uint TotalDetectionMs;
        public uint PreprocessingMs;

        /// Total size: ~28.7 KB
        public static readonly int SizeInBytes = 28700;

        public LandmarkDetectionResult()
        {
            FaceData = new FaceKeypoints();
            HandData = new HandKeypoints();
            FrameNumber = 0;
            DetectionEnabled = 0;
            FaceDetected = 0;
            HandsDetected = 0;
            Reserved = 0;
            TotalDetectionMs = 0;
            PreprocessingMs = 0;
        }
    }
}
```

## 3. High-Level Wrapper Class

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace AiGirl.Landmarks
{
    /// High-level wrapper for landmark detection
    public class LandmarkDetector : IDisposable
    {
        private const int FRAME_WIDTH = 640;
        private const int FRAME_HEIGHT = 480;
        private const int FRAME_CHANNELS = 3;
        private const int FRAME_BUFFER_SIZE = FRAME_WIDTH * FRAME_HEIGHT * FRAME_CHANNELS;

        private bool isInitialized = false;
        private bool isEnabled = false;

        /// Landmark face detection data
        public class FaceData
        {
            public int FaceCount { get; set; }
            public Vector3[][] Landmarks { get; set; }  // [face_id][landmark_id]
            public float[] Confidences { get; set; }
            public uint FrameNumber { get; set; }
            public uint LatencyMs { get; set; }

            public FaceData(int maxFaces = 5)
            {
                Landmarks = new Vector3[maxFaces][];
                for (int i = 0; i < maxFaces; i++)
                {
                    Landmarks[i] = new Vector3[468];  // 468 face landmarks
                }
                Confidences = new float[maxFaces];
            }
        }

        /// Landmark hand detection data
        public class HandData
        {
            public int HandCount { get; set; }
            public Vector3[][] Landmarks { get; set; }  // [hand_id][landmark_id]
            public float[] Confidences { get; set; }
            public byte[] HandTypes { get; set; }  // 0=right, 1=left
            public uint FrameNumber { get; set; }
            public uint LatencyMs { get; set; }

            public HandData()
            {
                Landmarks = new Vector3[2][];
                for (int i = 0; i < 2; i++)
                {
                    Landmarks[i] = new Vector3[21];  // 21 hand landmarks
                }
                Confidences = new float[2];
                HandTypes = new byte[2];
            }
        }

        /// Initialize landmark detection system
        public bool Initialize(string modelPath)
        {
            try
            {
                int result = LandmarkDetectionApi.LoadLandmarkModels(modelPath);
                if (result != 0)
                {
                    Debug.LogError($"Failed to load landmark models from {modelPath}: {result}");
                    return false;
                }

                isInitialized = true;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Exception during landmark detection init: {ex.Message}");
                return false;
            }
        }

        /// Enable or disable landmark detection
        public bool SetEnabled(bool enabled)
        {
            if (!isInitialized)
            {
                Debug.LogWarning("Cannot enable landmark detection - not initialized");
                return false;
            }

            int result = LandmarkDetectionApi.EnableLandmarkDetection(enabled ? 1 : 0);
            if (result == 0)
            {
                isEnabled = enabled;
                return true;
            }

            Debug.LogError($"Failed to set landmark detection enabled={enabled}: {result}");
            return false;
        }

        /// Set detection confidence thresholds
        public bool SetThresholds(float faceThreshold, float handThreshold)
        {
            if (!isInitialized)
            {
                Debug.LogWarning("Cannot set thresholds - landmark detection not initialized");
                return false;
            }

            // Clamp to valid range
            faceThreshold = Mathf.Clamp01(faceThreshold);
            handThreshold = Mathf.Clamp01(handThreshold);

            int result = LandmarkDetectionApi.SetLandmarkDetectionThreshold(faceThreshold, handThreshold);
            if (result == 0)
            {
                return true;
            }

            Debug.LogError($"Failed to set thresholds: {result}");
            return false;
        }

        /// Detect face and hand landmarks in frame
        /// Returns true if detection succeeded (check FaceCount/HandCount for actual detections)
        public bool DetectLandmarks(
            byte[] frameBuffer,
            out FaceData faceData,
            out HandData handData
        )
        {
            faceData = new FaceData();
            handData = new HandData();

            if (!isInitialized || !isEnabled)
            {
                Debug.LogWarning("Landmark detection not initialized or enabled");
                return false;
            }

            if (frameBuffer == null || frameBuffer.Length != FRAME_BUFFER_SIZE)
            {
                Debug.LogError($"Invalid frame buffer size: {frameBuffer?.Length ?? 0} (expected {FRAME_BUFFER_SIZE})");
                return false;
            }

            try
            {
                // Pin buffer for P/Invoke
                GCHandle handle = GCHandle.Alloc(frameBuffer, GCHandleType.Pinned);

                var result = new LandmarkDetectionResult();
                int ret = LandmarkDetectionApi.GetFaceAndHands(handle.AddrOfPinnedObject(), ref result);

                handle.Free();

                if (ret != 0)
                {
                    string error = LandmarkDetectionApi.GetLandmarkDetectionLastError();
                    Debug.LogWarning($"Landmark detection failed: {ret} ({error})");
                    return false;
                }

                // Convert to managed format
                ParseFaceData(result.FaceData, faceData);
                ParseHandData(result.HandData, handData);

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Exception during landmark detection: {ex.Message}");
                return false;
            }
        }

        /// Get diagnostics as JSON string
        public string GetStats()
        {
            if (!isInitialized)
            {
                return "{}";
            }

            var buffer = new System.Text.StringBuilder(1024);
            int result = LandmarkDetectionApi.GetLandmarkDetectionStats(buffer.ToString(), 1024);

            if (result == 0)
            {
                return buffer.ToString();
            }

            return "{}";
        }

        /// Cleanup and unload models
        public void Dispose()
        {
            if (isInitialized)
            {
                SetEnabled(false);
                LandmarkDetectionApi.UnloadLandmarkModels();
                isInitialized = false;
            }
        }

        // =====================================================================
        // Helper Methods
        // =====================================================================

        private void ParseFaceData(FaceKeypoints src, FaceData dst)
        {
            dst.FaceCount = (int)Math.Max(0, Math.Min(5, src.NumFaces));
            dst.FrameNumber = src.FrameNumber;
            dst.LatencyMs = src.DetectionMs;

            for (int f = 0; f < dst.FaceCount; f++)
            {
                dst.Confidences[f] = src.Confidence[f];

                // Convert 468 landmarks to Vector3 array
                for (int i = 0; i < 468; i++)
                {
                    int idx = i * 3;
                    dst.Landmarks[f][i] = new Vector3(
                        src.Landmarks[f * 468 * 3 + idx + 0],      // x (0-1)
                        src.Landmarks[f * 468 * 3 + idx + 1],      // y (0-1)
                        src.Landmarks[f * 468 * 3 + idx + 2]       // z (0-1)
                    );
                }
            }
        }

        private void ParseHandData(HandKeypoints src, HandData dst)
        {
            dst.HandCount = (int)Math.Max(0, Math.Min(2, src.NumHands));
            dst.FrameNumber = src.FrameNumber;
            dst.LatencyMs = src.DetectionMs;

            for (int h = 0; h < dst.HandCount; h++)
            {
                dst.Confidences[h] = src.Confidence[h];
                dst.HandTypes[h] = src.HandType[h];

                // Convert 21 landmarks to Vector3 array
                for (int i = 0; i < 21; i++)
                {
                    int idx = i * 3;
                    dst.Landmarks[h][i] = new Vector3(
                        src.Landmarks[h * 21 * 3 + idx + 0],       // x (0-1)
                        src.Landmarks[h * 21 * 3 + idx + 1],       // y (0-1)
                        src.Landmarks[h * 21 * 3 + idx + 2]        // z (0-1)
                    );
                }
            }
        }
    }
}
```

## 4. Sticker Renderer Integration Example

```csharp
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace AiGirl.Stickers
{
    /// Renders 3D stickers on detected landmarks
    public class StickerRenderer : MonoBehaviour
    {
        [SerializeField]
        private Material faceStickerMaterial;

        [SerializeField]
        private Material handStickerMaterial;

        private LandmarkDetector detector;
        private Texture2D outputTexture;
        private Texture2D frameTexture;

        private Mesh faceMesh;
        private Mesh handMesh;

        private void OnEnable()
        {
            // Initialize landmark detection
            detector = new LandmarkDetector();
            if (!detector.Initialize("./models/mediapipe"))
            {
                Debug.LogError("Failed to initialize landmark detection");
                return;
            }

            detector.SetEnabled(true);
            detector.SetThresholds(0.5f, 0.5f);  // Default thresholds

            // Initialize output texture
            outputTexture = new Texture2D(640, 480, TextureFormat.RGB24, false);
            frameTexture = new Texture2D(640, 480, TextureFormat.RGB24, false);

            // Create mesh templates
            CreateFaceMesh();
            CreateHandMesh();
        }

        private void OnDisable()
        {
            detector?.Dispose();
            if (outputTexture != null) Destroy(outputTexture);
            if (frameTexture != null) Destroy(frameTexture);
        }

        /// Process frame with landmark detection and sticker rendering
        public void ProcessFrame(byte[] rawFrameBuffer)
        {
            // Detect landmarks
            if (!detector.DetectLandmarks(rawFrameBuffer, out var faceData, out var handData))
            {
                return;
            }

            // Render stickers on detected landmarks
            if (faceData.FaceCount > 0)
            {
                RenderFaceStickers(faceData);
            }

            if (handData.HandCount > 0)
            {
                RenderHandStickers(handData);
            }
        }

        private void RenderFaceStickers(LandmarkDetector.FaceData faceData)
        {
            for (int f = 0; f < faceData.FaceCount; f++)
            {
                if (faceData.Confidences[f] < 0.5f)
                    continue;  // Skip low-confidence detections

                // Get key facial features
                var landmarks = faceData.Landmarks[f];
                var leftEye = landmarks[33];      // MediaPipe landmark 33
                var rightEye = landmarks[263];    // MediaPipe landmark 263
                var noseTip = landmarks[4];
                var mouthCenter = landmarks[13];

                // Render stickers on landmarks
                DrawEyeSticker(leftEye, "left_eye.png");
                DrawEyeSticker(rightEye, "right_eye.png");
                DrawNoseSticker(noseTip, "nose_decoration.png");
                DrawLipsSticker(mouthCenter, "lips.png");
            }
        }

        private void RenderHandStickers(LandmarkDetector.HandData handData)
        {
            for (int h = 0; h < handData.HandCount; h++)
            {
                if (handData.Confidences[h] < 0.5f)
                    continue;

                var landmarks = handData.Landmarks[h];
                string handSide = handData.HandTypes[h] == 0 ? "right" : "left";

                // Draw hand skeleton
                DrawHandSkeleton(landmarks);

                // Draw joint stickers
                foreach (var joint in landmarks)
                {
                    DrawJointSticker(joint, $"{handSide}_hand_jewel.png");
                }
            }
        }

        // =====================================================================
        // Coordinate Conversion Helpers
        // =====================================================================

        /// Convert normalized coordinates (0-1) to screen pixels (640x480)
        private Vector2 NormalizedToPixels(Vector3 normalizedPoint)
        {
            return new Vector2(
                normalizedPoint.x * 640,
                normalizedPoint.y * 480
            );
        }

        /// Convert pixel coordinates to Unity screen space (0-1)
        private Vector2 PixelsToScreenSpace(Vector2 pixelCoords)
        {
            return new Vector2(
                pixelCoords.x / 640.0f,
                1.0f - (pixelCoords.y / 480.0f)  // Flip Y for screen space
            );
        }

        // =====================================================================
        // Sticker Rendering Methods (Placeholder)
        // =====================================================================

        private void DrawEyeSticker(Vector3 position, string stickerName)
        {
            var screenPos = PixelsToScreenSpace(NormalizedToPixels(position));
            // TODO: Render sticker at screenPos
        }

        private void DrawNoseSticker(Vector3 position, string stickerName)
        {
            var screenPos = PixelsToScreenSpace(NormalizedToPixels(position));
            // TODO: Render sticker at screenPos
        }

        private void DrawLipsSticker(Vector3 position, string stickerName)
        {
            var screenPos = PixelsToScreenSpace(NormalizedToPixels(position));
            // TODO: Render sticker at screenPos with animation
        }

        private void DrawJointSticker(Vector3 position, string stickerName)
        {
            var screenPos = PixelsToScreenSpace(NormalizedToPixels(position));
            // TODO: Render small jewel sticker at screenPos
        }

        private void DrawHandSkeleton(Vector3[] landmarks)
        {
            // Draw connections between hand joints
            var connections = new[]
            {
                (0, 1), (1, 2), (2, 3), (3, 4),      // Thumb
                (0, 5), (5, 6), (6, 7), (7, 8),      // Index
                (0, 9), (9, 10), (10, 11), (11, 12), // Middle
                (0, 13), (13, 14), (14, 15), (15, 16), // Ring
                (0, 17), (17, 18), (18, 19), (19, 20)  // Pinky
            };

            foreach (var (start, end) in connections)
            {
                var p1 = PixelsToScreenSpace(NormalizedToPixels(landmarks[start]));
                var p2 = PixelsToScreenSpace(NormalizedToPixels(landmarks[end]));
                // TODO: Draw line between p1 and p2
            }
        }

        // =====================================================================
        // Mesh Creation
        // =====================================================================

        private void CreateFaceMesh()
        {
            faceMesh = new Mesh();
            // TODO: Create face topology mesh
        }

        private void CreateHandMesh()
        {
            handMesh = new Mesh();
            // TODO: Create hand skeleton mesh
        }
    }
}
```

## 5. Usage Example in Main Application

```csharp
using UnityEngine;
using AiGirl.Landmarks;
using AiGirl.Stickers;

namespace AiGirl.Demo
{
    public class StickerDemo : MonoBehaviour
    {
        [SerializeField]
        private RawImage videoDisplay;

        [SerializeField]
        private StickerRenderer stickerRenderer;

        private WebCamTexture webcamTexture;
        private byte[] frameBuffer;
        private bool isRunning = false;

        private void Start()
        {
            // Initialize webcam
            webcamTexture = new WebCamTexture();
            webcamTexture.Play();

            frameBuffer = new byte[640 * 480 * 3];
            isRunning = true;
        }

        private void Update()
        {
            if (!isRunning || webcamTexture == null || !webcamTexture.isPlaying)
                return;

            // Read frame from webcam
            Color32[] colors = webcamTexture.GetPixels32();
            ConvertToRGB24(colors, frameBuffer);

            // Process with sticker rendering
            stickerRenderer.ProcessFrame(frameBuffer);

            // Display output
            UpdateDisplay();
        }

        private void ConvertToRGB24(Color32[] colors, byte[] output)
        {
            for (int i = 0; i < colors.Length; i++)
            {
                output[i * 3 + 0] = colors[i].r;
                output[i * 3 + 1] = colors[i].g;
                output[i * 3 + 2] = colors[i].b;
            }
        }

        private void UpdateDisplay()
        {
            // TODO: Update raw image with processed frame
        }

        private void OnDestroy()
        {
            if (webcamTexture != null)
            {
                webcamTexture.Stop();
                Destroy(webcamTexture);
            }
            isRunning = false;
        }
    }
}
```

## 6. Error Handling Best Practices

```csharp
public static class LandmarkErrorHandler
{
    public static void ThrowIfError(int returnCode, string context)
    {
        switch ((LandmarkDetectionError)returnCode)
        {
            case LandmarkDetectionError.Success:
                return;
            case LandmarkDetectionError.Disabled:
                throw new InvalidOperationException(
                    $"Landmark detection disabled. Call EnableLandmarkDetection(1) first. Context: {context}");
            case LandmarkDetectionError.ModelsNotLoaded:
                throw new InvalidOperationException(
                    $"Landmark models not loaded. Call LoadLandmarkModels() first. Context: {context}");
            case LandmarkDetectionError.CudaError:
                throw new InvalidOperationException(
                    $"GPU error during landmark detection. Check CUDA/driver. Context: {context}");
            case LandmarkDetectionError.InvalidBuffer:
                throw new ArgumentNullException(
                    $"Invalid buffer pointer. Ensure buffers are properly allocated. Context: {context}");
            case LandmarkDetectionError.FrameSizeMismatch:
                throw new ArgumentException(
                    $"Frame size must be 640×480 RGB. Context: {context}");
            case LandmarkDetectionError.Timeout:
                throw new TimeoutException(
                    $"Landmark detection timeout (GPU stalled?). Context: {context}");
            case LandmarkDetectionError.OutOfMemory:
                throw new OutOfMemoryException(
                    $"Insufficient GPU/system memory for landmark detection. Context: {context}");
            default:
                throw new InvalidOperationException(
                    $"Unknown landmark detection error: {returnCode}. Context: {context}");
        }
    }

    public static bool TryDetect(
        LandmarkDetector detector,
        byte[] frameBuffer,
        out LandmarkDetector.FaceData faces,
        out LandmarkDetector.HandData hands)
    {
        faces = new LandmarkDetector.FaceData();
        hands = new LandmarkDetector.HandData();

        try
        {
            return detector.DetectLandmarks(frameBuffer, out faces, out hands);
        }
        catch (InvalidOperationException ex)
        {
            Debug.LogWarning($"Detection disabled: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Unexpected error during landmark detection: {ex.Message}");
            return false;
        }
    }
}
```

## 7. Performance Tuning Tips

```csharp
public class LandmarkPerformanceConfig
{
    /// Recommended settings for RTX 2080+
    public static void SetHighPerformance(LandmarkDetector detector)
    {
        // Allow higher recall
        detector.SetThresholds(
            faceThreshold: 0.4f,   // Lower threshold = more detections
            handThreshold: 0.4f
        );
    }

    /// Recommended settings for lower-end GPU
    public static void SetLowPerformance(LandmarkDetector detector)
    {
        // Be more selective to reduce latency
        detector.SetThresholds(
            faceThreshold: 0.7f,   // Higher threshold = fewer detections
            handThreshold: 0.7f
        );
    }

    /// Balanced settings for general use
    public static void SetBalanced(LandmarkDetector detector)
    {
        detector.SetThresholds(
            faceThreshold: 0.5f,   // Default
            handThreshold: 0.5f
        );
    }

    /// For low-light environments
    public static void SetLowLight(LandmarkDetector detector)
    {
        detector.SetThresholds(
            faceThreshold: 0.35f,  // More permissive
            handThreshold: 0.35f
        );
    }

    /// For maximum throughput (skip some frames)
    public static class AdaptiveFrameSkipping
    {
        private static int frameCount = 0;

        public static bool ShouldDetectLandmarks(int skipEveryNFrames)
        {
            bool shouldDetect = (frameCount % skipEveryNFrames) == 0;
            frameCount++;
            return shouldDetect;
        }

        /// Detect faces every frame, hands every other frame
        public static (bool detectFace, bool detectHand) AdaptiveSkipping()
        {
            return (true, (frameCount % 2) == 0);
        }
    }
}
```

## Performance Expectations

| Hardware | Configuration | FPS | Notes |
|----------|---------------|-----|-------|
| RTX 2080 Ti | Face + Hand + Diffusion | 30 | Ideal |
| RTX 2080 | Face + Hand + Diffusion | 24-28 | Good |
| RTX 2070 | Face only + Diffusion | 20-24 | Acceptable |
| GTX 1080 | Diffusion only (detection disabled) | 15-20 | Limited |

## References

- [MediaPipe Face Mesh](https://google.github.io/mediapipe/solutions/face_mesh)
- [MediaPipe Hands](https://google.github.io/mediapipe/solutions/hands)
- [P/Invoke Best Practices](https://docs.microsoft.com/en-us/dotnet/framework/interop/marshaling-different-types)
- [Unity GPU Texture Handling](https://docs.unity3d.com/ScriptReference/Texture2D.html)

---

**Version:** 1.0  
**Last Updated:** May 2026
