# Phase 1 Status: C++ Inference Engine Foundation

## ✅ Completed

### Project Structure
- [x] Directory layout with `src/`, `models/`, `captures/`, `scripts/`
- [x] Visual Studio solution file (`Kiosk.sln`)
- [x] CMake build system (`src/InferenceEngine/CMakeLists.txt`)

### C++ Headers (P/Invoke Interface)
- [x] `inference_engine.h` — main P/Invoke entry points (InitPipeline, ProcessFrame, SetFilter, CaptureStill, ShutdownPipeline)
- [x] `frame_buffer.h` — shared memory protocol (16-byte header + RGB data)
- [x] `shared_memory.h` — Windows named shared memory wrapper
- [x] `stream_diffusion_pipeline.h` — streaming diffusion pipeline interface
- [x] `controlnet_utils.h` — ControlNet edge extraction and face detection
- [x] `filter_configs.h` — filter registry and configuration
- [x] `camera_capture.h` — camera abstraction

### C++ Implementation
- [x] `inference_engine.cpp` — P/Invoke entry point implementations
- [x] `shared_memory.cpp` — Windows file mapping implementation
- [x] `filter_configs.cpp` — hardcoded 4 filters (dreamy, cinematic, anime, background_replace)
- [x] `stream_diffusion_pipeline.cpp` — stub with FPS counter
- [x] `controlnet_utils.cpp` — stub placeholders
- [x] `camera_capture.cpp` — stub placeholders
- [x] `test_harness.cpp` — console test application

### Configuration
- [x] `models/filters.json` — filter definitions (prompts, LoRA paths, settings)
- [x] `.gitignore` — excludes models, builds, binaries
- [x] `README.md` — project overview and build instructions
- [x] `scripts/build.ps1` — Windows build script

## ⏳ TODO: TensorRT Integration (Phase 1 Critical Path)

The DLL currently **compiles but stubs out inference**. To make Phase 1 "gate" pass (30+ fps real-time filtering), implement:

### 1. **TensorRT Engine Loading**
   - **File**: `stream_diffusion_pipeline.cpp` → `LoadTensorRTEngine()`
   - **What**: Load serialized `.trt` engine from disk using TensorRT C++ API
   - **Steps**:
     - Create `nvinfer1::IRuntime` from CUDA context
     - Deserialize engine from file
     - Create execution context
     - Allocate GPU buffers for inputs/outputs
   - **Effort**: ~200 lines of C++ code
   - **Blocker**: Requires pre-compiled `.trt` engines (see "Models" section below)

### 2. **Frame Preprocessing** 
   - **File**: `stream_diffusion_pipeline.cpp` → `PreprocessFrame()`
   - **What**: Resize 640×480 RGB → 512×512, normalize to [-1, 1], extract ControlNet conditioning
   - **Steps**:
     - Use OpenCV `cv::resize()` for downscaling
     - Normalize pixel values: `(pixel / 255.0) * 2.0 - 1.0`
     - Call `ControlNetUtils::ExtractCannyEdges()` for edge map
     - Combine input + edges into TensorRT input buffer
   - **Effort**: ~150 lines
   - **Dependencies**: OpenCV headers/linking (already in CMakeLists.txt)

### 3. **TensorRT Inference**
   - **File**: `stream_diffusion_pipeline.cpp` → `RunInference()`
   - **What**: Execute TensorRT engine
   - **Steps**:
     - Enqueue inputs to execution context bindings
     - Call `enqueueV3()` or `execute()` to run GPU kernels
     - Wait for CUDA stream completion
   - **Effort**: ~100 lines
   - **Blocker**: Requires understanding of TensorRT binding API

### 4. **Frame Postprocessing**
   - **File**: `stream_diffusion_pipeline.cpp` → `PostprocessFrame()`
   - **What**: Denormalize [-1, 1] → [0, 255] and convert to uint8 RGB
   - **Steps**:
     - Denormalize: `(output + 1.0) / 2.0 * 255.0`
     - Clip to [0, 255]
     - Cast to uint8
   - **Effort**: ~100 lines
   - **Dependencies**: None

### 5. **ControlNet Canny Edge Extraction**
   - **File**: `controlnet_utils.cpp` → `ExtractCannyEdges()`
   - **What**: Real-time edge detection for face/pose anchoring
   - **Steps**:
     - Convert RGB → grayscale via OpenCV
     - Apply Gaussian blur
     - Run Canny edge detector
   - **Effort**: ~80 lines
   - **Dependencies**: OpenCV (already linked)

### 6. **Shared Memory Frame Exchange**
   - **File**: `frame_buffer.h/cpp` → `FrameBuffer::Create()` and read/write methods
   - **Current**: Stubs exist, need actual Windows file mapping impl
   - **Effort**: ~150 lines (mostly done in `shared_memory.cpp`, just needs `FrameBuffer` wrapper)

**Total TensorRT integration effort**: ~800 lines of C++ code

## ⏳ TODO: Models & Engines (Blocking)

Before the DLL can run inference, we need:

1. **Download model weights** (requires access to HuggingFace)
   - `models/sd-turbo/` — Stable Diffusion Turbo weights
   - `models/controlnet-canny/` — ControlNet for edge conditioning
   - `models/loras/` — Dreamy, cinematic, anime LoRA fine-tunes
   - **Size**: ~15 GB total
   - **Script**: `scripts/download_models.ps1` (TODO)

2. **Compile TensorRT engines** (requires CUDA + TensorRT installed)
   - Use `trtexec` or StreamDiffusion's export script
   - Engines are GPU-specific (RTX 4090 engine ≠ RTX 3080 engine)
   - Engines are filter-specific (dreamy.trt ≠ cinematic.trt)
   - Output: `models/tensorrt/{filter}/engine.trt`
   - **Script**: `scripts/build_engines.ps1` (TODO)
   - **Time**: ~15-20 min per filter on RTX 4090

## Phase 1 Gate Criteria

```
✅ DLL compiles without errors
❓ DLL loads and initializes without crashing  (blocked on engine files)
❓ ProcessFrame() runs at 30+ fps              (blocked on TensorRT impl)
❓ Output looks correct (not gray noise)       (blocked on full impl)
```

## Next Immediate Action

**Option A**: Focus on getting a minimal inference loop working
- Requires: TensorRT engine files (download + compile, ~20 min setup)
- Effort: Implement TensorRT loading + inference (~500 LOC)
- Outcome: Real pipeline producing output at 5-10 fps on CPU fallback

**Option B**: Build C# app in parallel (Phase 2)
- Can start scaffolding WinUI 3 app immediately
- P/Invoke signatures are defined (won't change)
- Allows testing DLL integration while inference is being optimized

**Recommendation**: Start with Option B (C# app) while gathering models. Once models are ready, implement TensorRT in parallel.

## Files Ready to Review

- `src/InferenceEngine/include/*.h` — All type definitions and interface contracts
- `src/InferenceEngine/src/inference_engine.cpp` — Main P/Invoke entry point
- `models/filters.json` — Filter configurations (correct schema for Phase 2+)
- `CMakeLists.txt` — Build system (should compile as-is)
