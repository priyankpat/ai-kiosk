# Landmark Detection System - Quick Reference

## Files Created

| File | Purpose | Size |
|------|---------|------|
| `DESIGN_CPP_LANDMARKS.md` | Full architecture & design (13 sections) | 27 KB |
| `src/InferenceEngine/include/landmarks_export.h` | Production C++ header | 14 KB |
| `LANDMARKS_IMPLEMENTATION_SUMMARY.md` | Implementation roadmap | 11 KB |
| `CSHARP_LANDMARKS_EXAMPLE.md` | C# integration examples | 15 KB |
| `LANDMARKS_QUICK_REFERENCE.md` | This file | - |

**Total Documentation: ~77 KB of detailed specs and examples**

---

## Data Structures at a Glance

### FaceKeypoints (28,156 bytes)
```cpp
struct FaceKeypoints {
    uint32_t frame_number;          // Frame counter
    int32_t num_faces;              // 0-5 faces detected
    uint32_t detection_ms;          // Inference time
    float landmarks[5][468*3];      // 468 points × 3 coords per face
    float confidence[5];            // Per-face confidence (0-1)
    uint8_t eye_state[5];           // Eye open/closed/occluded
};
```

### HandKeypoints (536 bytes)
```cpp
struct HandKeypoints {
    uint32_t frame_number;          // Frame counter
    int32_t num_hands;              // 0-2 hands detected
    uint32_t detection_ms;          // Inference time
    float landmarks[2][21*3];       // 21 joints × 3 coords per hand
    float confidence[2];            // Per-hand confidence (0-1)
    uint8_t hand_type[2];           // 0=right, 1=left
};
```

### LandmarkDetectionResult (~28.7 KB)
```cpp
struct LandmarkDetectionResult {
    FaceKeypoints face_data;
    HandKeypoints hand_data;
    uint32_t frame_number;
    uint8_t detection_enabled;
    uint8_t face_detected;
    uint8_t hands_detected;
    uint32_t total_detection_ms;
};
```

---

## P/Invoke Function Reference

### Control Functions

| Function | Purpose | Blocking |
|----------|---------|----------|
| `EnableLandmarkDetection(enable)` | Toggle detection on/off | No |
| `LoadLandmarkModels(path)` | Load models from disk | Yes (~200ms) |
| `UnloadLandmarkModels()` | Free GPU memory | No |
| `SetLandmarkDetectionThreshold(f,h)` | Set confidence thresholds | No |

### Detection Functions

| Function | Input | Output | Time | GPU Mem |
|----------|-------|--------|------|---------|
| `GetFaceKeypoints(frame, out)` | 640×480 RGB | FaceKeypoints | 15-20ms | 80MB |
| `GetHandKeypoints(frame, out, mask)` | 640×480 RGB | HandKeypoints | 8-12ms | 40MB |
| `GetFaceAndHands(frame, out)` | 640×480 RGB | LandmarkDetectionResult | 18-25ms | 120MB |

### Diagnostics

| Function | Purpose | Output |
|----------|---------|--------|
| `GetLandmarkDetectionStats(buf, size)` | Get metrics as JSON | Detection stats |
| `GetLandmarkDetectionLastError()` | Get error message | Error string |

---

## Integration Checklist

### Before You Start
- [ ] Review `DESIGN_CPP_LANDMARKS.md` (sections 1-3)
- [ ] Understand data structures (section 2)
- [ ] Understand P/Invoke interface (section 3)
- [ ] Check performance targets (section 6)

### C++ Implementation
- [ ] Create `landmarks_detector.cpp`
  - Wrap MediaPipe Face Mesh
  - Wrap MediaPipe Hands
  - Handle GPU memory allocation
  - Load/unload models from disk

- [ ] Create `landmarks_export.cpp`
  - Implement 8 exported functions
  - Add error handling
  - Wire to StreamDiffusionPipeline
  - Add performance tracking

- [ ] Update existing files
  - Add LandmarkDetector member to pipeline
  - Call GetFaceAndHands() in ProcessFrame()
  - Store results for C# to query

### C# Integration
- [ ] Define P/Invoke struct wrappers
  - Use `[StructLayout(LayoutKind.Sequential, Pack=1)]`
  - Marshal arrays with `[MarshalAs(...)]`
  
- [ ] Create high-level wrapper class
  - Initialize/cleanup
  - Handle error codes
  - Convert to managed types (Vector3, etc.)

- [ ] Integrate with sticker renderer
  - Parse landmarks
  - Render stickers at landmark positions
  - Handle multi-face/multi-hand

### Testing
- [ ] Unit tests (data structure alignment)
- [ ] Integration tests (detection accuracy)
- [ ] Performance tests (FPS, latency)
- [ ] Error handling tests

---

## Common Tasks

### Enable Detection at Startup
```cpp
EnableLandmarkDetection(1);
LoadLandmarkModels("./models/mediapipe");
```

### Detect Face and Hands Each Frame
```cpp
LandmarkDetectionResult result;
int ret = GetFaceAndHands(frame_buffer, &result);
if (ret == 0) {
    for (int i = 0; i < result.face_data.num_faces; i++) {
        // Use result.face_data.landmarks[i][...]
    }
    for (int i = 0; i < result.hand_data.num_hands; i++) {
        // Use result.hand_data.landmarks[i][...]
    }
}
```

### Disable Detection to Save GPU Memory
```cpp
EnableLandmarkDetection(0);
UnloadLandmarkModels();
// Frees ~200MB VRAM
```

### Handle Low-Light Conditions
```cpp
SetLandmarkDetectionThreshold(0.35f, 0.35f);  // More permissive
```

### Optimize for Lower-End GPU
```cpp
SetLandmarkDetectionThreshold(0.7f, 0.7f);  // More selective
// Or skip every other frame:
if (frame_count % 2 == 0) {
    GetFaceAndHands(frame, &result);
}
```

---

## Coordinate System

### Input: Image Space (0.0 - 1.0)
```
y=0.0 ┌───────────┐ width=640
      │   Face    │
      │  Landmarks│ height=480
y=1.0 └───────────┘
      x=0.0      x=1.0

// Convert to pixels:
int pixel_x = normalized_x * 640;
int pixel_y = normalized_y * 480;
```

### MediaPipe Face Mesh Landmark Indices
- **0-16:** Silhouette (jaw outline)
- **17-21:** Left eyebrow
- **22-26:** Right eyebrow
- **27-29:** Nose
- **33-37:** Left eye
- **38-42:** Right eye
- **61-67:** Mouth
- **48-467:** Face topology, contours

### MediaPipe Hand Skeleton
```
0: Wrist
├─ 1-4: Thumb (MCP, PIP, DIP, TIP)
├─ 5-8: Index finger
├─ 9-12: Middle finger
├─ 13-16: Ring finger
└─ 17-20: Pinky finger
```

---

## Performance Targets

| Component | Target | RTX 2080 | RTX 2070 |
|-----------|--------|----------|----------|
| Face detection | <20ms | 15-18ms | 18-22ms |
| Hand detection | <12ms | 8-10ms | 10-12ms |
| Combined | <25ms | 18-22ms | 22-25ms |
| Main diffusion | 40-80ms | 50-70ms | 70-100ms |
| **Total** | **30+ FPS** | 24-28 FPS | 18-24 FPS |

---

## Error Codes

| Code | Name | Cause | Solution |
|------|------|-------|----------|
| 0 | SUCCESS | Operation succeeded | - |
| -1 | DISABLED | Detection not enabled | Call `EnableLandmarkDetection(1)` |
| -2 | MODELS_NOT_LOADED | Models not in VRAM | Call `LoadLandmarkModels(path)` |
| -3 | CUDA_ERROR | GPU error | Check CUDA/driver, restart DLL |
| -4 | INVALID_BUFFER | Null/invalid pointer | Check buffer allocation |
| -5 | FRAME_SIZE_MISMATCH | Not 640×480 | Resize frame before detection |
| -6 | TIMEOUT | GPU timeout/stall | Reduce resolution or skip frames |
| -7 | OUT_OF_MEMORY | Insufficient VRAM | Unload other GPU models |

---

## Configuration

### Default Thresholds
- Face confidence threshold: 0.5
- Hand confidence threshold: 0.5

### Recommended Tuning
- **High recall (more false positives):** 0.3-0.4
- **Balanced (default):** 0.5
- **High precision (fewer detections):** 0.7-0.8
- **Very strict:** >0.9

### Environment Variables
```cpp
// Optional (future): Add to config.json
{
  "landmark_detection": {
    "enabled": true,
    "face_threshold": 0.5,
    "hand_threshold": 0.5,
    "max_faces": 5,
    "max_hands": 2,
    "detection_resolution": "full",  // or "half" for 320×240
    "model_quantization": "fp32"     // or "int8"
  }
}
```

---

## Memory Layout

### Input Frame Buffer (921,616 bytes)
```
[FrameBufferHeader: 16 bytes]
[Frame data: 640×480×3 = 921,600 bytes]
  └─ Row-major RGB: [R0 G0 B0 R1 G1 B1 ...]
```

### Output Buffers (Caller-allocated)
- `FaceKeypoints`: 28,156 bytes
- `HandKeypoints`: 536 bytes
- `LandmarkDetectionResult`: ~28.7 KB

---

## GPU Memory Usage

| Component | VRAM | Notes |
|-----------|------|-------|
| Face Mesh model | 80 MB | Loaded via LoadLandmarkModels() |
| Hands model | 40 MB | Loaded via LoadLandmarkModels() |
| Diffusion pipeline | 6 GB | Main inference engine |
| **Total** | ~6.1 GB | On RTX 2080 Ti |

---

## Next Implementation Phases

### Phase 1: C++ Backend (2-3 weeks)
- [ ] Implement landmark detection functions
- [ ] Integrate with StreamDiffusionPipeline
- [ ] Add performance tracking and stats
- [ ] Build and test DLL exports

### Phase 2: C# Wrapper (1 week)
- [ ] Create P/Invoke declarations
- [ ] Implement high-level wrapper class
- [ ] Add error handling
- [ ] Write unit tests

### Phase 3: Sticker Rendering (2-3 weeks)
- [ ] Parse landmark coordinates
- [ ] Render stickers on detected landmarks
- [ ] Handle multi-face/multi-hand
- [ ] Optimize rendering performance

### Phase 4: Performance Optimization (1 week)
- [ ] Profile and benchmark
- [ ] Implement adaptive frame skipping if needed
- [ ] Consider model quantization
- [ ] Target 30+ FPS on RTX 2080

---

## References & Resources

### Documentation
1. `DESIGN_CPP_LANDMARKS.md` - Full 13-section design document
2. `CSHARP_LANDMARKS_EXAMPLE.md` - C# integration examples
3. `LANDMARKS_IMPLEMENTATION_SUMMARY.md` - Implementation roadmap

### External References
- [MediaPipe Face Mesh](https://google.github.io/mediapipe/solutions/face_mesh)
- [MediaPipe Hands](https://google.github.io/mediapipe/solutions/hands)
- [TensorFlow Lite C++](https://www.tensorflow.org/lite/guide/inference)
- [P/Invoke Best Practices](https://docs.microsoft.com/en-us/dotnet/framework/interop/)

---

## Quick Troubleshooting

### Issue: "Detection disabled" error
**Solution:** Call `EnableLandmarkDetection(1)` before detection

### Issue: "Models not loaded" error
**Solution:** Call `LoadLandmarkModels("./models/mediapipe")`

### Issue: Slow FPS with detection enabled
**Solutions:**
1. Skip detection every other frame
2. Reduce detection resolution (set in config)
3. Use quantized models (int8)
4. Upgrade GPU (RTX 2080+)

### Issue: Low detection accuracy
**Solutions:**
1. Lower confidence threshold: `SetLandmarkDetectionThreshold(0.35f, 0.35f)`
2. Improve lighting conditions
3. Ensure frames are properly cropped/aligned

### Issue: GPU out of memory
**Solutions:**
1. Disable detection: `EnableLandmarkDetection(0)`
2. Unload models: `UnloadLandmarkModels()`
3. Reduce diffusion batch size
4. Upgrade GPU VRAM

---

## Key Design Principles

1. **Zero-Copy Protocol:** Input frames used directly, no buffer copying
2. **Parallel Tracks:** Detection runs alongside main inference
3. **Graceful Degradation:** Can disable detection without breaking pipeline
4. **Simple P/Invoke:** Minimal marshaling overhead
5. **Configurable:** Thresholds, model paths, resolution adjustable
6. **Performance-First:** 30+ FPS target on modern hardware

---

**Version:** 1.0  
**Last Updated:** May 2026  
**Maintainer:** AI Girl Project Team
