# AI Girl — Wedding/Event Kiosk with Real-Time AI Filters

A high-performance Windows native kiosk application for weddings and events featuring real-time AI diffusion filters, photo booth mode, AI portrait generation, and interactive guest wall display.

## Architecture

- **Frontend**: C# WinUI 3 (.NET 8) for the kiosk UI
- **Inference**: Native C++ DLL wrapping StreamDiffusion + TensorRT + CUDA
- **Communication**: P/Invoke between C# and C++ (zero IPC overhead)
- **GPU**: RTX 4080/4090 with local inference (30+ fps real-time)

## Project Structure

```
src/
  Kiosk/                # C# WinUI 3 application
  InferenceEngine/      # C++ native DLL (TensorRT, CUDA, StreamDiffusion)
models/                 # AI model weights (gitignored)
captures/               # Runtime output (raw and processed photos)
scripts/                # Setup and build scripts
```

## Phase 1: C++ Inference Engine DLL

Currently implementing the foundation for real-time streaming inference.

### Build

**Prerequisites**:
- Visual Studio 2022 with C++ workload
- CUDA Toolkit 12.x
- TensorRT 10.0.1
- CMake 3.22+
- vcpkg (optional, for dependency management)

**Build steps** (Windows):
```powershell
cd src/InferenceEngine
cmake -B build -G "Visual Studio 17 2022" -DCMAKE_BUILD_TYPE=Release
cmake --build build --config Release
```

**Output**: `build/bin/InferenceEngine.dll`

### Test

```bash
cd build/bin
InferenceTest.exe
```

## Next Steps

1. **Phase 1** (current): Build and test C++ DLL with console harness
2. **Phase 2**: Scaffold C# WinUI 3 app, integrate DLL via P/Invoke
3. **Phase 3**: Add photo booth and portrait generation
4. **Phase 4**: Multi-monitor guest wall display

## Configuration

Filters are defined in `models/filters.json`. Each filter specifies:
- Model path and LoRA weights
- Inference parameters (strength, steps, ControlNet conditioning)
- Prompts for diffusion

## Performance Targets

- Real-time filter: 30+ fps, <50ms latency
- Portrait generation: 5-8 seconds on RTX 4090
- VRAM: <15GB peak

## Development Notes

- All P/Invoke signatures are in `Kiosk/Services/InferenceService.cs`
- Shared memory protocol: 16-byte header + raw frame data (row-major RGB)
- Filter configs hardcoded in `filter_configs.cpp` for Phase 1, will load from JSON in Phase 2
