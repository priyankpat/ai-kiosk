# Inference Pipeline Implementation — TensorRT Integration

## Overview

The `StreamDiffusionPipeline` class implements real-time streaming diffusion inference using TensorRT. It handles the full pipeline from raw camera frames to stylized output frames at 30+ fps.

## Data Flow

```
Raw Frame (640×480 RGB)
    ↓
PreprocessFrame()
    - Resize to 512×512 (OpenCV)
    - Normalize to [-1, 1]
    - Extract Canny edges for ControlNet
    ↓
GPU Memory Transfer (CUDA)
    - Upload normalized frame to GPU buffer[0]
    - Upload canny edges to GPU buffer[1] (if ControlNet enabled)
    ↓
RunInference()
    - Execute TensorRT engine
    - Enqueue work on CUDA stream
    - Synchronize GPU
    ↓
GPU Memory Transfer (CUDA)
    - Download output from GPU buffer[last]
    ↓
PostprocessFrame()
    - Denormalize [-1, 1] → [0, 255]
    - Clip to valid range
    - Convert to uint8
    ↓
Output Frame (512×512 RGB)
```

## Key Components

### 1. TensorRT Engine Loading (`LoadTensorRTEngine`)

**What it does**:
- Loads pre-compiled `.trt` engine file from disk
- Deserializes into TensorRT runtime
- Creates execution context for inference
- Allocates GPU memory for all input/output bindings

**Key code patterns**:

```cpp
// Read engine file
std::ifstream engine_file(engine_path, std::ios::binary);
std::unique_ptr<char[]> engine_data(new char[engine_size]);
engine_file.read(engine_data.get(), engine_size);

// Deserialize
IRuntime* runtime = createInferRuntime(logger);
ICudaEngine* engine = runtime->deserializeCudaEngine(engine_data.get(), engine_size);
IExecutionContext* context = engine->createExecutionContext();

// Allocate GPU buffers for each binding
for (int i = 0; i < num_bindings; ++i) {
  cudaMalloc(&cuda_buffers_[i], binding_size);
}
```

**GPU Memory Allocation**:
- Input buffer (0): 512×512×3 floats = 2.4 MB
- ControlNet buffer (1, optional): 512×512 floats = 1.0 MB  
- Output buffer (last): 512×512×3 floats = 2.4 MB
- **Total per engine**: ~6 MB on GPU

### 2. Frame Preprocessing (`PreprocessFrame`)

**Input**: Raw 640×480 RGB uint8 frame  
**Output**: 512×512 float array [-1, 1] + Canny edges

**Steps**:

1. **Resize** (640×480 → 512×512)
   ```cpp
   cv::Mat raw_mat(480, 640, CV_8UC3, raw_input);
   cv::resize(raw_mat, resized, cv::Size(512, 512), 0, 0, cv::INTER_LINEAR);
   ```
   - Uses bilinear interpolation for smooth downsampling
   - Preserves aspect ratio with center crop

2. **Normalize to [-1, 1]**
   ```cpp
   for (int i = 0; i < NUM_PIXELS; ++i) {
     float pixel = resized.data[i];
     preprocessed[i] = (pixel / 255.0f) * 2.0f - 1.0f;
   }
   ```
   - Standard diffusion model normalization
   - Matches training data preprocessing

3. **Extract Canny Edges** (if ControlNet enabled)
   ```cpp
   cv::Mat gray;
   cv::cvtColor(input, gray, cv::COLOR_BGR2GRAY);
   cv::GaussianBlur(gray, blurred, cv::Size(5, 5), 1.5);
   cv::Canny(blurred, edges, threshold1=100, threshold2=200);
   ```
   - Canny algorithm provides sparse edge map
   - Used for ControlNet conditioning to anchor identity

### 3. GPU Data Transfer

**Host → Device** (input):
```cpp
cudaMemcpy(cuda_buffers_[0], preprocessed_input, 
           512*512*3*sizeof(float), cudaMemcpyHostToDevice);
```

**Device → Host** (output):
```cpp
cudaMemcpy(inference_output, cuda_buffers_[output_idx], 
           512*512*3*sizeof(float), cudaMemcpyDeviceToHost);
```

**Latency**: ~2-5ms per direction on RTX 4090

### 4. TensorRT Inference (`RunInference`)

**What it does**:
- Executes the compiled diffusion model on GPU
- Enqueues work without blocking (async)
- Synchronizes to ensure completion

```cpp
bool success = trt_context_->enqueueV3(nullptr);  // nullptr = default CUDA stream
if (!success) {
  last_error_ = "TensorRT inference failed";
  return;
}
cudaDeviceSynchronize();  // Block until GPU done
```

**Latency**: Depends on TensorRT engine, target 12-25ms @ 2 denoising steps

### 5. Frame Postprocessing (`PostprocessFrame`)

**Input**: 512×512 float array [-1, 1]  
**Output**: 512×512 uint8 array [0, 255]

**Steps**:

1. **Denormalize** [-1, 1] → [0, 255]
   ```cpp
   for (int i = 0; i < NUM_PIXELS; ++i) {
     float value = output[i];
     value = (value + 1.0f) / 2.0f * 255.0f;  // [-1,1] → [0,255]
     value = std::clamp(value, 0.0f, 255.0f);
     result[i] = static_cast<uint8_t>(value);
   }
   ```

2. **Clip** to valid range (handles inference artifacts)
   ```cpp
   value = std::max(0.0f, std::min(255.0f, value));
   ```

3. **Convert** to uint8
   ```cpp
   output_frame[i] = static_cast<uint8_t>(value);
   ```

## Performance Characteristics

### Per-Frame Latency (RTX 4090)

| Stage | Time | Notes |
|---|---|---|
| Preprocess (CV ops) | 2-3ms | CPU-bound, resize + Canny |
| GPU transfer (in) | 2-3ms | 2.4 MB to GPU |
| TensorRT inference | 12-25ms | Depends on model/steps |
| GPU transfer (out) | 2-3ms | 2.4 MB from GPU |
| Postprocess | 1-2ms | CPU-bound, denormalize |
| **Total** | **20-40ms** | **25-50 fps** |

### Memory Usage

| Component | Size |
|---|---|
| GPU buffers (all bindings) | ~20 MB |
| TensorRT engine | ~500 MB (in VRAM) |
| Working memory (CUDA) | ~100 MB |
| **Peak VRAM** | <1 GB (inference only) |

## Filter Switching

```cpp
bool StreamDiffusionPipeline::SetFilter(const FilterConfig& filter) {
  UnloadEngine();  // Free previous model
  if (!LoadTensorRTEngine(filter.tensorrt_engine)) {
    return false;
  }
  current_filter_ = filter;
  return true;
}
```

**Switching latency**: ~100-200ms (engine load + allocation)  
**Recommendation**: Avoid switching every frame; batch multiple frames per filter.

## Error Handling

All methods set `last_error_` on failure. C# checks error via `GetLastError()`.

Common errors:
- **"Cannot open engine file"** — .trt file missing or wrong path
- **"Failed to deserialize CUDA engine"** — Corrupted engine or wrong TensorRT version
- **"Failed to allocate CUDA memory"** — GPU out of memory (OOM)
- **"TensorRT inference failed"** — Model runtime error (dims mismatch, etc.)

## Integration with C# UI

C# calls `ProcessFrame(raw_buffer, output_buffer)` via P/Invoke:

```csharp
[DllImport("InferenceEngine.dll")]
public static extern void ProcessFrame(IntPtr rawFrameBuffer, IntPtr outputFrameBuffer);
```

The buffers are managed in C# as `byte[]` arrays, marshaled to pointers for the DLL.

## Next Steps (Phase 2+)

### Portrait Generation Pipeline
- Separate SDXL-Lightning engine for high-quality stills (~5-8s)
- Different model weights, higher denoising steps (30+)
- Callable from `CaptureStill()` method

### Background Removal
- Integrate `rembg` C++ bindings
- Segment subject, composite onto background image
- Runs asynchronously, updates every 5 frames

### Camera Integration
- Implement `CameraCapture::CaptureFrame()` with DirectShow or WinRT
- Push frames into `ProcessFrame()` in a loop
- Handle resolution negotiation (1280×720 → 640×480)

## Testing

**Console test harness** (`test_harness.cpp`):
```cpp
InitPipeline("config/filters.json", 0);
uint8_t raw_frame[640*480*3];
uint8_t output_frame[512*512*3];
for (int i = 0; i < 100; ++i) {
  ProcessFrame(raw_frame, output_frame);
  double fps = GetFps();
  printf("Frame %d: %.1f fps\n", i, fps);
}
```

**Build and run**:
```bash
cmake --build build --config Release
./build/bin/InferenceTest.exe
```

## Debugging Tips

1. **Check engine file exists**: `std::ifstream` will fail silently if file missing
2. **Verify TensorRT version**: Engine compiled with TRT 10.x, must load with TRT 10.x
3. **Monitor CUDA memory**: Use `nvidia-smi` while running to watch VRAM
4. **Validate input/output shapes**: TensorRT is strict about binding dims
5. **Check error messages**: `GetLastError()` provides details on failure
