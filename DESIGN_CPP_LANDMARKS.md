# C++ Landmark Export System Design
## Real-time Face and Hand Landmark Detection for Stickers

**Document Version:** 1.0  
**Date:** May 2026  
**Target:** InferenceEngine.dll P/Invoke Interface  

---

## 1. Executive Summary

This document describes the design of a real-time landmark detection subsystem within InferenceEngine.dll. The system exports face (468 points) and hand (21 points × 2 hands) keypoints from MediaPipe models via P/Invoke to C# for sticker rendering and augmentation.

**Key Goals:**
- Zero-copy buffer protocol for frame data
- Real-time performance: 30+ FPS on 640x480 input
- Optional/toggleable detection (can be disabled for pure inference performance)
- Minimal marshaling overhead
- Multi-face/multi-hand support

---

## 2. Data Structures

### 2.1 Face Landmarks (FaceKeypoints)

MediaPipe Face Mesh generates 468 facial landmarks in 3D space.

```cpp
#pragma pack(push, 1)
struct FaceKeypoints {
  // Metadata
  uint32_t frame_number;           // Frame counter (monotonic)
  int32_t num_faces;               // Number of detected faces (0-N)
  uint32_t detection_ms;           // Inference latency in milliseconds
  
  // Per-face landmark array: [num_faces][468][3]
  // Each landmark is (x, y, z) where:
  //   - x, y: normalized 0.0-1.0 in image space (left=0, right=1, top=0, bottom=1)
  //   - z: depth estimate (0.0-1.0, deeper = positive)
  // Storage: 468 * 3 floats per face
  float landmarks[5][468 * 3];     // Support up to 5 faces (1404 floats = 5616 bytes)
  
  // Confidence score per face
  float confidence[5];              // 0.0-1.0, detection threshold typically 0.5
  
  // Flags for irises (eyes)
  // Bit 0-1: left eye state (0=closed, 1=open, 2=occluded)
  // Bit 2-3: right eye state
  uint8_t eye_state[5];
};
#pragma pack(pop)
// Total size: 4 + 4 + 4 + (5 * 1404 * 4) + (5 * 4) + 5 = 28,156 bytes
```

**Landmark Indices (MediaPipe Face Mesh):**
- **Silhouette:** landmarks 0-16 (jaw outline)
- **Left eyebrow:** 17-21
- **Right eyebrow:** 22-26
- **Nose:** 27-29
- **Left eye:** 33-37 (and iris 468-471 in extended set)
- **Right eye:** 38-42 (and iris 472-475)
- **Mouth:** 61-67 (outer), 78-82 (inner)
- **Face ovality:** Selected silhouette + cheek points

### 2.2 Hand Landmarks (HandKeypoints)

MediaPipe Hands generates 21 keypoints per hand.

```cpp
#pragma pack(push, 1)
struct HandKeypoints {
  // Metadata
  uint32_t frame_number;           // Frame counter (monotonic)
  int32_t num_hands;               // 0, 1, or 2
  uint32_t detection_ms;           // Inference latency
  
  // Per-hand landmark array: [num_hands][21][3]
  // Hand skeleton:
  //   0:  wrist
  //   1-4:  thumb (mcp, pip, dip, tip)
  //   5-8:  index (mcp, pip, dip, tip)
  //   9-12: middle (mcp, pip, dip, tip)
  //   13-16: ring (mcp, pip, dip, tip)
  //   17-20: pinky (mcp, pip, dip, tip)
  float landmarks[2][21 * 3];      // 2 hands × 21 points × 3 coords = 126 floats
  
  // Confidence per hand (detection + tracking)
  float confidence[2];
  
  // Hand classification
  // 0 = right hand, 1 = left hand (handedness)
  uint8_t hand_type[2];
};
#pragma pack(pop)
// Total size: 4 + 4 + 4 + (2 * 21 * 3 * 4) + (2 * 4) + 2 = 536 bytes
```

### 2.3 Combined Detection Result

For convenience, a wrapper struct for calling GetFaceAndHands():

```cpp
#pragma pack(push, 1)
struct LandmarkDetectionResult {
  FaceKeypoints face_data;
  HandKeypoints hand_data;
  
  // Overall detection flags
  uint32_t frame_number;           // Frame this detection was run on
  uint8_t detection_enabled;       // Boolean: is landmark detection active?
  uint8_t face_detected;           // Boolean: face found
  uint8_t hands_detected;          // Boolean: any hand found
  uint8_t reserved;
  
  // Performance metrics
  uint32_t total_detection_ms;     // Face + hand detection time
  uint32_t preprocessing_ms;       // Image preprocessing (resize, etc)
};
#pragma pack(pop)
// Total size: ~28.7 KB
```

---

## 3. P/Invoke Interface

All functions exported from InferenceEngine.dll with `extern "C"` and `__declspec(dllexport)`.

### 3.1 Landmark Detection Functions

#### 3.1.1 EnableLandmarkDetection()

```cpp
// Enable or disable real-time landmark detection
// Detection adds ~15-20ms per frame (GPU dependent)
// RETURNS: 0 on success, -1 on error
EXPORT_API int EnableLandmarkDetection(int enable);
```

**Usage Pattern (C#):**
```csharp
[DllImport("InferenceEngine.dll")]
public static extern int EnableLandmarkDetection(int enable);

// Enable detection
EnableLandmarkDetection(1);
// Disable for raw inference speed
EnableLandmarkDetection(0);
```

#### 3.1.2 GetFaceKeypoints()

```cpp
// Extract face landmarks from input frame buffer
// 
// PARAMETERS:
//   - raw_frame_buffer: Pointer to frame data (640×480 RGB, uint8_t)
//   - face_output: Pointer to FaceKeypoints struct (caller allocated)
//
// RETURNS:
//   - Positive: number of faces detected
//   - 0: no faces detected
//   - -1: error (detection disabled or invalid buffer)
//   - -2: detection model not loaded
//
// THREAD SAFETY: NOT thread-safe; call from single thread
// BLOCKING: ~15-20ms GPU time
EXPORT_API int GetFaceKeypoints(
  const uint8_t* raw_frame_buffer,
  FaceKeypoints* face_output
);
```

**Buffer Format:**
- Input: 640 × 480 × 3 bytes (RGB, row-major)
- Output: FaceKeypoints struct, 28,156 bytes, caller-allocated

**Error Codes:**
- `-1`: Detection disabled or buffer null
- `-2`: Face detection model not initialized
- `-3`: CUDA error during inference
- `-4`: Frame size mismatch (expected 640×480)

#### 3.1.3 GetHandKeypoints()

```cpp
// Extract hand landmarks from input frame buffer
// Detects both left and right hands simultaneously
//
// PARAMETERS:
//   - raw_frame_buffer: Pointer to frame data (640×480 RGB)
//   - hand_output: Pointer to HandKeypoints struct (caller allocated)
//   - hand_mask: Optional output for hand segmentation mask (can be nullptr)
//                If provided, must be 640×480 uint8_t (0=no hand, 1-255=hand ID)
//
// RETURNS:
//   - Positive: number of hands detected (1 or 2)
//   - 0: no hands detected
//   - -1: error (detection disabled or invalid buffer)
//   - -2: error (hand detection model not loaded)
//
// THREAD SAFETY: NOT thread-safe
// BLOCKING: ~8-12ms GPU time
EXPORT_API int GetHandKeypoints(
  const uint8_t* raw_frame_buffer,
  HandKeypoints* hand_output,
  uint8_t* hand_mask = nullptr  // Optional segmentation output
);
```

**Confidence Thresholds:**
- Face detection: 0.5 default (adjustable via SetDetectionThreshold)
- Hand detection: 0.5 default
- Below threshold: num_faces/num_hands = 0

#### 3.1.4 GetFaceAndHands()

```cpp
// Fused detection for both face and hands in single pass
// More efficient than calling both separately (shared preprocessing)
//
// PARAMETERS:
//   - raw_frame_buffer: 640×480 RGB frame
//   - result: Pointer to LandmarkDetectionResult (caller allocated)
//
// RETURNS:
//   - 0: success (check result->face_detected and result->hands_detected)
//   - -1: error (detection disabled)
//   - -2: error (models not loaded)
//   - -3: error (CUDA failure)
//
// PERFORMANCE: ~20-25ms total (vs ~25-30ms calling separately)
// This is the recommended entry point for sticker rendering
EXPORT_API int GetFaceAndHands(
  const uint8_t* raw_frame_buffer,
  LandmarkDetectionResult* result
);
```

### 3.2 Configuration Functions

#### 3.2.1 SetLandmarkDetectionThreshold()

```cpp
// Adjust confidence thresholds for face and hand detection
//
// PARAMETERS:
//   - face_threshold: 0.0-1.0 (default 0.5)
//   - hand_threshold: 0.0-1.0 (default 0.5)
//
// RETURNS: 0 on success, -1 on error
EXPORT_API int SetLandmarkDetectionThreshold(
  float face_threshold,
  float hand_threshold
);
```

**Tuning Guide:**
- **0.3-0.4:** High recall, more false positives
- **0.5:** Default balance
- **0.7-0.8:** High precision, may miss weak detections
- **>0.9:** Very strict, only high-confidence detections

#### 3.2.2 LoadLandmarkModels()

```cpp
// Explicitly load MediaPipe models from disk
// Called automatically by EnableLandmarkDetection() but can be pre-loaded
//
// PARAMETERS:
//   - model_dir: Path to directory containing:
//     - face_landmark_model.tflite (or .onnx)
//     - hand_landmark_model.tflite
//
// RETURNS:
//   - 0: success
//   - -1: model_dir path null or doesn't exist
//   - -2: face model file missing
//   - -3: hand model file missing
//   - -4: CUDA error loading models to GPU
//
// THREAD SAFETY: NOT thread-safe; call during init only
// TIMING: ~100-300ms (GPU copy)
EXPORT_API int LoadLandmarkModels(const char* model_dir);
```

#### 3.2.3 UnloadLandmarkModels()

```cpp
// Unload and free landmark detection models
// Reduces VRAM usage (~200MB freed)
//
// RETURNS: 0 on success, -1 on error
EXPORT_API int UnloadLandmarkModels();
```

### 3.3 Diagnostics

#### 3.3.1 GetLandmarkDetectionStats()

```cpp
// Get performance metrics for landmark detection
//
// PARAMETERS:
//   - stats_buffer: Char buffer for JSON output (caller allocated, >= 1024 bytes)
//   - buffer_size: Size of stats_buffer
//
// OUTPUT FORMAT (JSON):
// {
//   "enabled": true,
//   "models_loaded": true,
//   "face_threshold": 0.5,
//   "hand_threshold": 0.5,
//   "last_frame_faces": 1,
//   "last_frame_hands": 2,
//   "avg_face_detect_ms": 18.5,
//   "avg_hand_detect_ms": 10.2,
//   "total_frames_processed": 1523,
//   "total_faces_detected": 1847,
//   "total_hands_detected": 3102,
//   "gpu_memory_mb": 215
// }
//
// RETURNS: 0 on success, -1 if buffer too small
EXPORT_API int GetLandmarkDetectionStats(
  char* stats_buffer,
  int buffer_size
);
```

---

## 4. Integration Points in StreamDiffusionPipeline

### 4.1 Architecture

The landmark detection system operates as an **optional parallel track** alongside the main inference pipeline:

```
Input Frame (640×480)
    ↓
[Preprocessing: resize, normalize, etc]
    ├─→ Main Path: Diffusion Inference
    │   ├─→ TensorRT ControlNet/Unet inference
    │   └─→ Output: Stylized image (512×512)
    │
    └─→ Landmark Detection Path (Optional)
        ├─→ MediaPipe Face Mesh inference
        ├─→ MediaPipe Hands inference
        └─→ Output: FaceKeypoints + HandKeypoints
```

### 4.2 Placement in StreamDiffusionPipeline

**Header (`stream_diffusion_pipeline.h`):**

```cpp
class StreamDiffusionPipeline {
private:
  // ... existing members ...
  
  // Landmark detection subsystem
  bool landmarks_enabled_ = false;
  class LandmarkDetector* landmark_detector_ = nullptr;
  
  // Stats tracking
  struct {
    uint32_t face_detections_total = 0;
    uint32_t hand_detections_total = 0;
    uint64_t landmark_detect_time_us = 0;
  } landmark_stats_;
};
```

**Implementation (`stream_diffusion_pipeline.cpp`):**

```cpp
// In ProcessFrame():
void StreamDiffusionPipeline::ProcessFrame(const uint8_t* raw_frame, uint8_t* output_frame) {
  auto frame_start = std::chrono::high_resolution_clock::now();
  
  // 1. Preprocessing (shared with landmark detection)
  float* preprocessed = AllocatePreprocessBuffer();
  PreprocessFrame(raw_frame, preprocessed, nullptr);
  
  // 2. Main inference path (TensorRT)
  RunInference(preprocessed, inference_output_);
  
  // 3. Optional landmark detection (parallel, non-blocking if needed)
  if (landmarks_enabled_) {
    DetectLandmarks(raw_frame);  // ~18-25ms, can be async
  }
  
  // 4. Postprocessing
  PostprocessFrame(inference_output_, output_frame);
  
  FreePreprocessBuffer(preprocessed);
}
```

### 4.3 Initialization Sequence

```
InitPipeline(config_path, filter_index)
  ├─→ Load TensorRT engine (existing)
  ├─→ Optionally pre-load landmark models
  │   └─→ LoadLandmarkModels(model_dir) [optional]
  └─→ Set landmark detection enabled flag
```

### 4.4 Threading Model

**Current Design: Single-threaded**
- All detection runs on the calling thread
- GPU inference is serialized with main pipeline
- No async/background processing in v1

**Future (v2): Async Detection**
- Spawn background thread for landmark detection
- Use double-buffering for landmark output
- Signal C# with updated landmark data

---

## 5. Buffer Protocol Specification

### 5.1 Memory Layout

**Input Buffer (Shared Memory):**
```
FrameBufferHeader (16 bytes, existing)
  ├─ write_index:   uint32_t (frame counter)
  ├─ width:         uint32_t (640)
  ├─ height:        uint32_t (480)
  ├─ channels:      uint8_t  (3 for RGB)
  ├─ status:        uint8_t
  └─ reserved:      uint16_t

Frame Data (640 × 480 × 3 = 921,600 bytes)
  └─ Row-major RGB format [R0 G0 B0 R1 G1 B1 ...]
```

**Output Buffers (Caller-allocated):**

*FaceKeypoints*
```
struct {
  uint32_t frame_number;           [0-3]
  int32_t num_faces;               [4-7]
  uint32_t detection_ms;           [8-11]
  float landmarks[5][1404];        [12-5615]       (5 faces × 468 pts × 3 floats)
  float confidence[5];             [5616-5635]     (5 × 4 bytes)
  uint8_t eye_state[5];            [5636-5640]
  [padding]                        [5641-8155]
}
Size: 28,156 bytes
Alignment: 4-byte
```

*HandKeypoints*
```
struct {
  uint32_t frame_number;           [0-3]
  int32_t num_hands;               [4-7]
  uint32_t detection_ms;           [8-11]
  float landmarks[2][63];          [12-515]        (2 hands × 21 pts × 3 floats)
  float confidence[2];             [516-523]
  uint8_t hand_type[2];            [524-525]
  [padding]                        [526-535]
}
Size: 536 bytes
Alignment: 4-byte
```

### 5.2 Coordinate System

**Normalized Image Space (0.0-1.0):**
- **x-axis:** 0.0 = left edge, 1.0 = right edge
- **y-axis:** 0.0 = top edge, 1.0 = bottom edge
- **z-axis (depth):** 0.0 = far, 1.0 = near (relative to face/hand)

**Conversion to Pixel Space (C#):**
```csharp
public static Vector3 LandmarkToPixels(Vector3 normalized, int imageWidth, int imageHeight)
{
    return new Vector3(
        normalized.X * imageWidth,
        normalized.Y * imageHeight,
        normalized.Z  // Keep normalized depth
    );
}
```

### 5.3 Confidence Scoring

**Per-Face Confidence:**
- Range: 0.0-1.0
- Interpretation: Probability that detected landmarks are correct
- Threshold: Below 0.5 = unreliable (default)
- Usage: Filter out poor detections in C#

**Per-Hand Confidence:**
- Range: 0.0-1.0
- Interpretation: Tracking confidence (detection + continuity)
- Threshold: Below 0.5 = reject
- Both hands scored independently

### 5.4 Error Handling

**Return Codes (Unified):**
```cpp
enum class LandmarkDetectionError {
  SUCCESS = 0,
  DISABLED = -1,
  MODELS_NOT_LOADED = -2,
  CUDA_ERROR = -3,
  INVALID_BUFFER = -4,
  FRAME_SIZE_MISMATCH = -5,
  TIMEOUT = -6
};
```

**C# Exception Mapping:**
```csharp
public static void CheckError(int returnCode, string context)
{
    switch (returnCode)
    {
        case 0:
            return;
        case -1:
            throw new InvalidOperationException($"Landmark detection disabled: {context}");
        case -2:
            throw new InvalidOperationException($"Landmark models not loaded: {context}");
        case -3:
            throw new CudaException($"GPU error during detection: {context}");
        // ... etc
    }
}
```

---

## 6. Performance Considerations

### 6.1 Latency Analysis

**Per-Frame Costs (GPU-dependent, RTX 2080 baseline):**

| Operation | Time | GPU Memory |
|-----------|------|-----------|
| Face Mesh inference (468 landmarks) | 12-18ms | ~80MB |
| Hand detection (2 hands) | 6-10ms | ~40MB |
| Combined (fused) | 18-25ms | ~120MB |
| Main diffusion inference | 40-80ms | ~6GB |
| **Total with detection** | **60-105ms** | **~6.1GB** |
| **Total without detection** | **40-80ms** | **~6GB** |

**Detection adds ~30% overhead** when enabled.

### 6.2 Real-Time Feasibility

**Target Frame Rate: 30 FPS (33ms per frame)**

- Diffusion inference: 40-80ms (bottleneck)
- Landmark detection: 18-25ms (fits in margin)
- Conclusion: **Feasible on high-end GPU** (RTX 2080+)

**For lower-end hardware:**
- **Option 1:** Skip landmark detection (disable)
- **Option 2:** Skip diffusion every other frame, detect landmarks on alternate frames
- **Option 3:** Run landmarks at lower resolution (320×240 input)

### 6.3 Optimization Strategies

#### 6.3.1 Model Quantization
- Use int8 quantized models (~4x faster)
- Trade: Slight accuracy loss
- Estimated gain: 2-3ms per detection

#### 6.3.2 Downsampled Input
- Detect on 320×240 input instead of 640×480
- Scale landmarks back to 640×480 space
- Estimated gain: 3-5ms per detection
- Trade: Reduced accuracy for small faces/hands

#### 6.3.3 Adaptive Frame Skipping
```cpp
// Detect faces every frame, hands every other frame
static int frame_counter = 0;
if (landmarks_enabled_) {
  GetFaceKeypoints(frame, face_out);
  if (frame_counter % 2 == 0) {
    GetHandKeypoints(frame, hand_out);
  }
  frame_counter++;
}
```

#### 6.3.4 Async Detection Pipeline (v2)
- Run landmark detection in background thread
- Return latest result (slight latency)
- Gain: Main inference unblocked

### 6.4 CPU vs GPU Trade-offs

**GPU Inference (Current Design):**
- Pros: Fast (18-25ms), leverages existing CUDA context
- Cons: Shares GPU memory with diffusion pipeline
- Best for: Real-time interactive stickers

**CPU Inference (Alternative):**
- Pros: No GPU memory contention
- Cons: Slower (80-150ms), requires MediaPipe C++ binding
- Best for: Offline processing

---

## 7. Integration with Sticker Rendering (C#)

### 7.1 Data Flow

```
C# Sticker Renderer
  ├─→ ProcessFrame(frame_buffer)
  │   ├─→ Call GetFaceAndHands(frame, &result)  [native DLL]
  │   └─→ Receive LandmarkDetectionResult
  │
  ├─→ Extract keypoints
  │   ├─→ FaceKeypoints.landmarks[0][...] → 468 3D points
  │   └─→ HandKeypoints.landmarks[...] → 21 3D points per hand
  │
  ├─→ Render stickers
  │   ├─→ Face detection? → Render 3D face mesh, AR makeup
  │   ├─→ Hand detection? → Render hand jewelry, finger tracking
  │   └─→ Bake into output_frame
  │
  └─→ Return processed frame
```

### 7.2 C# P/Invoke Declarations

```csharp
[DllImport("InferenceEngine.dll")]
public static extern int EnableLandmarkDetection(int enable);

[DllImport("InferenceEngine.dll")]
public static extern int GetFaceAndHands(
    IntPtr raw_frame_buffer,
    ref LandmarkDetectionResult result
);

[DllImport("InferenceEngine.dll")]
public static extern int SetLandmarkDetectionThreshold(
    float face_threshold,
    float hand_threshold
);

// Marshal structures
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct FaceKeypoints { ... }

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct HandKeypoints { ... }
```

### 7.3 Error Handling Example

```csharp
public class LandmarkDetector
{
    public bool TryDetectLandmarks(
        IntPtr frameBuffer,
        out FaceKeypoints face,
        out HandKeypoints hands)
    {
        var result = new LandmarkDetectionResult();
        int ret = GetFaceAndHands(frameBuffer, ref result);
        
        if (ret == 0)
        {
            face = result.face_data;
            hands = result.hand_data;
            return true;
        }
        
        face = default;
        hands = default;
        
        switch (ret)
        {
            case -1:
                Debug.LogWarning("Landmark detection disabled");
                return false;
            case -2:
                Debug.LogError("Landmark models not loaded");
                return false;
            default:
                Debug.LogError($"Detection error: {ret}");
                return false;
        }
    }
}
```

---

## 8. Testing Strategy

### 8.1 Unit Tests (C++)

```cpp
// test_landmarks.cpp
TEST(LandmarkDetection, FaceDetectionBasic) {
  uint8_t test_frame[640 * 480 * 3];
  FillTestFrame(test_frame);  // Load test image with faces
  
  FaceKeypoints result;
  int faces = GetFaceKeypoints(test_frame, &result);
  
  EXPECT_GT(faces, 0);
  EXPECT_GT(result.confidence[0], 0.5f);
  EXPECT_EQ(result.frame_number, /* expected counter */);
}

TEST(LandmarkDetection, HandDetectionTwoHands) {
  uint8_t test_frame[640 * 480 * 3];
  FillTestFrame(test_frame);  // Image with two visible hands
  
  HandKeypoints result;
  int hands = GetHandKeypoints(test_frame, &result);
  
  EXPECT_EQ(hands, 2);
  EXPECT_EQ(result.num_hands, 2);
  
  // Verify hand type (0=right, 1=left)
  EXPECT_THAT(result.hand_type, ElementsAre(0, 1));
}

TEST(LandmarkDetection, PerformanceBenchmark) {
  uint8_t test_frame[640 * 480 * 3];
  FaceKeypoints face;
  
  auto start = std::chrono::high_resolution_clock::now();
  for (int i = 0; i < 100; ++i) {
    GetFaceKeypoints(test_frame, &face);
  }
  auto end = std::chrono::high_resolution_clock::now();
  
  auto duration = std::chrono::duration_cast<std::chrono::milliseconds>(end - start);
  double avg_ms = duration.count() / 100.0;
  
  EXPECT_LT(avg_ms, 25.0);  // Should be < 25ms per detection
}
```

### 8.2 Integration Tests (C#)

```csharp
[Test]
public void DetectFaceInTestImage()
{
    InitPipeline("config.json", 0);
    EnableLandmarkDetection(1);
    
    byte[] testFrame = LoadTestImage("face_sample.png");
    GCHandle handle = GCHandle.Alloc(testFrame, GCHandleType.Pinned);
    
    var result = new LandmarkDetectionResult();
    int ret = GetFaceAndHands(handle.AddrOfPinnedObject(), ref result);
    
    Assert.AreEqual(0, ret);
    Assert.IsTrue(result.face_detected > 0);
    Assert.Greater(result.face_data.confidence[0], 0.5f);
    
    handle.Free();
}

[Test]
public void DetectTwoHandsSimultaneously()
{
    byte[] testFrame = LoadTestImage("hands_sample.png");
    GCHandle handle = GCHandle.Alloc(testFrame, GCHandleType.Pinned);
    
    var result = new LandmarkDetectionResult();
    int ret = GetFaceAndHands(handle.AddrOfPinnedObject(), ref result);
    
    Assert.AreEqual(0, ret);
    Assert.AreEqual(2, result.hand_data.num_hands);
    
    // Verify hand types (one left, one right)
    Assert.That(result.hand_data.hand_type, 
        Contains.Item((byte)0).Or.Contains.Item((byte)1));
    
    handle.Free();
}
```

---

## 9. Configuration and Tuning

### 9.1 Config File Parameters

Add to `config.json`:

```json
{
  "landmark_detection": {
    "enabled": true,
    "face_threshold": 0.5,
    "hand_threshold": 0.5,
    "max_faces": 5,
    "max_hands": 2,
    "detection_resolution": "full",  // "full" (640x480) or "half" (320x240)
    "model_quantization": "fp32",     // "fp32" or "int8"
    "async_detection": false,
    "model_dir": "./models/mediapipe"
  },
  "sticker_rendering": {
    "face_features": ["eyes", "lips", "nose", "face_outline"],
    "hand_features": ["joints", "bones", "confidence_viz"]
  }
}
```

### 9.2 Runtime Tuning

```cpp
// In C# initialization
EnableLandmarkDetection(1);
SetLandmarkDetectionThreshold(0.5f, 0.5f);  // Face and hand thresholds

// If detecting in low-light or at distance:
SetLandmarkDetectionThreshold(0.4f, 0.4f);  // More permissive

// If running on lower-end GPU:
LoadLandmarkModels("./models/mediapipe_quantized");  // int8 models
```

---

## 10. Future Enhancements

### 10.1 v1.1: Better Performance
- [ ] Model quantization support (int8)
- [ ] Adaptive resolution detection
- [ ] Optional iris landmark tracking (extended 479-point set)

### 10.2 v2.0: Async Detection
- [ ] Background detection thread
- [ ] Triple-buffering for zero-copy landmark exchange
- [ ] Callback registration for landmark updates

### 10.3 v2.1: Multi-Model Support
- [ ] Pose keypoints (17 COCO landmarks)
- [ ] Body segmentation masks
- [ ] Hand gesture recognition (rock-paper-scissors, etc.)

### 10.4 v3.0: Full Body Tracking
- [ ] Holistic model (face + body + hands in one pass)
- [ ] 3D pose estimation
- [ ] Motion capture export (FBX/glTF)

---

## 11. Dependencies and Requirements

### 11.1 Software Dependencies

| Component | Version | Purpose |
|-----------|---------|---------|
| MediaPipe | 0.8.10+ | Face Mesh, Hands detection |
| TensorFlow Lite | 2.10+ | Model inference runtime |
| CUDA | 11.8+ | GPU acceleration |
| cuDNN | 8.6+ | Deep learning kernels |
| OpenCV | 4.5+ | Image preprocessing |

### 11.2 Hardware Requirements

**Minimum (30 FPS without diffusion):**
- GPU: RTX 2060 or equivalent
- VRAM: 4GB
- RAM: 8GB

**Recommended (30 FPS with diffusion + detection):**
- GPU: RTX 2080 Ti or RTX 3080
- VRAM: 12GB+
- RAM: 16GB

---

## 12. Security and Safety

### 12.1 Buffer Bounds Checking

All P/Invoke functions validate:
- Null pointer checks on input buffers
- Output buffer size expectations (FaceKeypoints = 28,156 bytes, etc.)
- Frame dimensions match (640×480 expected)

### 12.2 Thread Safety

Current design: **NOT thread-safe**
- All detection runs on caller's thread
- Call from single-threaded context only
- In future: Add mutex for async path

### 12.3 CUDA Memory Management

- Models loaded to VRAM on explicit LoadLandmarkModels()
- Shared CUDA context with main pipeline
- Out-of-memory handled gracefully (return -3 CUDA_ERROR)

---

## 13. References

**MediaPipe Face Mesh:**
- 468 landmarks with optional iris (up to 478)
- https://google.github.io/mediapipe/solutions/face_mesh

**MediaPipe Hands:**
- 21 keypoints per hand, multi-hand detection
- https://google.github.io/mediapipe/solutions/hands

**TensorFlow Lite C++ API:**
- Inference runtime for model execution
- https://www.tensorflow.org/lite/guide/inference

---

## Appendix A: Example Integration Code (C++)

```cpp
// In StreamDiffusionPipeline::ProcessFrame()
void StreamDiffusionPipeline::ProcessFrame(const uint8_t* raw_frame, uint8_t* output_frame) {
  auto frame_start = std::chrono::high_resolution_clock::now();
  
  // 1. Main inference path
  float* preprocessed = AllocatePreprocessBuffer();
  PreprocessFrame(raw_frame, preprocessed, nullptr);
  RunInference(preprocessed, inference_output_);
  PostprocessFrame(inference_output_, output_frame);
  
  // 2. Optional landmark detection (parallel)
  if (landmarks_enabled_) {
    LandmarkDetectionResult landmarks;
    int ret = GetFaceAndHands(raw_frame, &landmarks);
    
    if (ret == 0) {
      // Store in shared buffer for C# to retrieve
      StoreDetectionResult(landmarks);
      
      // Update stats
      landmark_stats_.face_detections_total += landmarks.face_data.num_faces;
      landmark_stats_.hand_detections_total += landmarks.hand_data.num_hands;
    }
  }
  
  FreePreprocessBuffer(preprocessed);
  
  auto frame_end = std::chrono::high_resolution_clock::now();
  frame_count_++;
  UpdateFpsCounter();
}
```

---

## Appendix B: Glossary

- **Landmark:** A 2D/3D point on an object (face point, hand joint, etc.)
- **Keypoint:** Synonym for landmark
- **MediaPipe:** Google's ML framework for perception tasks
- **Inference:** Running a trained ML model to predict outputs
- **TensorRT:** NVIDIA's inference optimization engine
- **VRAM:** Video RAM on GPU
- **P/Invoke:** Platform Invoke, C#/.NET calling C++ DLL functions
- **Z-depth:** Distance from camera (normalized 0-1)
- **Confidence score:** Probability that detection is correct (0-1)
- **FPS:** Frames Per Second

---

**Document Revision History:**
- v1.0 (May 2026): Initial design, complete architecture
