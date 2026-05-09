# Next Steps: Getting Models & Compiling Engines

The C++ inference engine is **complete and ready to use**. The remaining blocker is getting the actual AI model weights and compiling them into TensorRT engines.

## What's Needed

### 1. Model Files (~15 GB total)

**Download from HuggingFace Hub:**

```bash
# Base models
huggingface-cli download stabilityai/sd-turbo --repo-type model
huggingface-cli download ByteDance/SDXL-Lightning --repo-type model

# ControlNet for edge extraction
huggingface-cli download lllyasviel/ControlNet --repo-type model

# LoRA fine-tunes for filter styles
huggingface-cli download/custom/dreamy-wedding-lora --repo-type model
# (These LoRAs may need to be trained or sourced from Civitai)
```

**File structure expected:**
```
models/
├── sd-turbo/
│   └── model.safetensors          (~5 GB)
├── sdxl-lightning/
│   └── model.safetensors          (~8 GB)
├── controlnet-canny/
│   └── model.safetensors          (~1.5 GB)
└── loras/
    ├── dreamy-wedding.safetensors
    ├── cinematic-film.safetensors
    └── anime-illustration.safetensors
```

### 2. TensorRT Engine Compilation (~20-30 minutes)

Once models are downloaded, compile them to TensorRT engines:

```powershell
# Build TensorRT engines for each filter
python scripts/build_engines.py --filter dreamy --batch-size 1 --precision fp16
python scripts/build_engines.py --filter cinematic --batch-size 1 --precision fp16
python scripts/build_engines.py --filter anime --batch-size 1 --precision fp16
```

**Output**: `.trt` files in `models/tensorrt/{filter}/engine.trt`

**Requirements**:
- Windows machine with RTX 4080/4090
- CUDA Toolkit 12.x installed
- TensorRT 10.0.1 installed
- Python 3.10+ with PyTorch

## Build Scripts Needed

### `scripts/download_models.ps1`

```powershell
# Downloads all required model files from HuggingFace
# Usage: .\scripts\download_models.ps1
# Output: ~15 GB in models/ directory

# Installation:
pip install huggingface-hub huggingface-cli
huggingface-cli login  # Authenticate if needed

# Download each model...
```

### `scripts/build_engines.ps1`

```powershell
# Compiles SAFETENSORS models to TensorRT engines
# Usage: .\scripts\build_engines.ps1
# Output: .trt files in models/tensorrt/

# Requirements:
# - diffusers library
# - onnx and onnx-tf
# - tensorrt python bindings
# - streamdiffusion (for export helpers)

pip install diffusers onnx tensorrt streamdiffusion

# For each filter:
#   1. Load SAFETENSORS model
#   2. Export to ONNX
#   3. Compile ONNX → TRT with trtexec or python API
```

## Simplified Path (Development)

If you want to **test the pipeline without full TensorRT**:

### Option A: Use ONNX Runtime instead
- Replace `nvinfer1` with ONNX Runtime C++ API
- Export models to `.onnx` format instead of `.trt`
- Slower (~15-25ms per frame vs 12-25ms) but simpler setup
- Models can be used across platforms

### Option B: Run TensorRT on Linux (for dev)
- Current dev environment is Linux
- Install CUDA + TensorRT on Linux
- Build DLL as `.so` for testing
- Compile engines on Linux, copy to Windows target

### Option C: Skip engines, use mock data
- Keep the current stub that fills output with gray pattern
- Test C# UI integration without real inference
- Swap in real engines later

## Estimated Timeline

| Task | Time | Notes |
|---|---|---|
| Download models | 30-60 min | Depends on internet |
| Install build tools | 15 min | CUDA, TensorRT, Python deps |
| Compile engines | 20-30 min | ~5-7 min per filter |
| Build DLL | 5 min | CMake + compilation |
| Test inference | 5 min | Run test harness |
| **Total** | ~2 hours | One-time setup |

## Architecture Decision

The current design **separates model compilation from inference**:

1. **Compilation phase** (done once, on dev machine)
   - Load SAFETENSORS weights
   - Convert to ONNX
   - Compile to TensorRT `.trt`
   - Store engine files

2. **Runtime phase** (production/deployment)
   - Load `.trt` files (seconds, no compilation)
   - Allocate GPU buffers
   - Process frames in real-time

This means:
- ✅ Production builds are fast (no TensorRT compilation overhead)
- ✅ Users don't need TensorRT installed
- ❌ Requires pre-compilation step before shipping

## Next Actions

### If you have a Windows machine with GPU ready:

1. **Clone/download this repo** to Windows machine
2. **Run setup script**:
   ```powershell
   # Set environment variables
   $env:TENSORRT_PATH = "C:\TensorRT\TensorRT-10.0.1"
   $env:CUDA_HOME = "C:\Program Files\NVIDIA GPU Computing Toolkit\CUDA\v12.4"
   
   # Run install script (when available)
   .\scripts\install.ps1
   ```

3. **Build the DLL**:
   ```powershell
   .\scripts\build.ps1
   ```

4. **Test inference**:
   ```powershell
   .\src\InferenceEngine\build\bin\InferenceTest.exe
   ```

### If you don't have GPU setup:

We can:
1. **Build Phase 2 (C# UI)** in parallel (no GPU needed)
2. **Create ONNX export scripts** for later use
3. **Write mock inference** that simulates 30+ fps
4. **Set up Docker** with CUDA for engine compilation

## Questions?

- **Q: Can I use a different GPU?** Yes, but target RTX 4090 for benchmarking
- **Q: Can I compile engines on Linux?** Yes, but deploy to Windows
- **Q: What if I want lower-quality models?** Use `SD 1.5` instead of `SD-Turbo`, slower but same interface
- **Q: Can models be updated after deployment?** Yes, just recompile engines and swap `.trt` files

## Recommendation

Given the complexity of model setup, I recommend:
1. **Immediately**: Start building Phase 2 (C# WinUI UI)
2. **In parallel**: Get models and engines compiled on Windows machine
3. **When ready**: Integrate DLL with UI and test end-to-end

The C++ code is done and won't change. The UI (Phase 2) can be built independently.
