# Unity Kiosk Project

Real-time AI filter kiosk built with Unity 2022 LTS and the InferenceEngine C++ DLL.

## Project Setup

### Prerequisites

- **Unity 2022.3.17f1 LTS** (or later 2022 LTS)
- **Visual Studio 2022** (for C# scripting)
- **InferenceEngine.dll** from the C++ project
- **Windows 10/11** (x64 only)

### Installation

1. **Open project in Unity Hub**:
   ```
   Unity → Open Project → select src/Kiosk folder
   ```

2. **Import InferenceEngine.dll**:
   - Copy `InferenceEngine.dll` to `Assets/Plugins/`
   - Select the DLL in Unity and set Platform = Standalone

3. **Create Scenes**:
   - Unity will prompt to create initial scene → accept
   - Or manually create via File → New Scene

4. **Configure paths**:
   - Update `configPath` in KioskController to point to `models/filters.json`
   - Or place config in `StreamingAssets/config/`

## Project Structure

```
Assets/
├── Scripts/
│   ├── InferenceService.cs        # P/Invoke wrapper for C++ DLL
│   ├── FrameRenderer.cs           # Renders processed frames
│   ├── CameraCapture.cs           # Camera input handling
│   ├── FilterManager.cs           # Filter selection
│   └── KioskController.cs         # Main orchestrator
├── Scenes/
│   ├── LiveFilter.unity           # Real-time filter mode
│   ├── PhotoBooth.unity           # Capture & process
│   └── GuestWall.unity            # Secondary display mode
├── Plugins/
│   └── InferenceEngine.dll        # C++ inference backend
├── UI/
│   ├── FilterButtons.prefab
│   ├── StatusPanel.prefab
│   └── CameraPreview.prefab
├── Materials/
│   └── FrameDisplay.mat           # Material for rendering frames
└── Shaders/
    └── FrameDisplay.shader        # Shader for frame display
```

## Core Classes

### InferenceService
Wrapper around the C++ DLL. Manages initialization, frame processing, and filter switching.

**Usage**:
```csharp
// Initialize
InferenceService.Instance.Initialize("config/filters.json", filterIndex: 0);

// Process frame
InferenceService.Instance.ProcessFrame(rawFrameBytes);

// Switch filter
InferenceService.Instance.SwitchFilter(1);

// Listen for processed frames
InferenceService.Instance.OnFrameProcessed += (frameData) => {
  // frameData is 512x512 RGB24 byte array
};
```

### CameraCapture
Handles camera input and resizes to 640×480 for inference.

**Usage**:
```csharp
// Subscribe to camera frames
cameraCapture.OnFrameCaptured += (frameData) => {
  InferenceService.Instance.ProcessFrame(frameData);
};
```

### FrameRenderer
Displays processed frames as a texture.

**Usage**:
```csharp
// Automatically subscribes to InferenceService.OnFrameProcessed
// Just assign the RawImage UI element in inspector
```

### FilterManager
Manages available filters and switching.

**Usage**:
```csharp
// Switch to filter
FilterManager.Instance.SwitchFilter(2);

// Cycle next/previous
FilterManager.Instance.NextFilter();
FilterManager.Instance.PreviousFilter();

// Listen for changes
FilterManager.Instance.OnFilterChanged += (filterId) => {
  Debug.Log($"Filter changed to {filterId}");
};
```

### KioskController
Main orchestrator that ties everything together.

## Scene Setup

### LiveFilter Scene

1. **Create Canvas**:
   - Right-click in Hierarchy → UI → Panel
   - Set Anchor to "Stretch to Parent"

2. **Add Camera Preview**:
   - Create → RawImage under Canvas
   - Assign to FrameRenderer's `displayImage` field

3. **Add Filter Buttons**:
   - Create Buttons for next/previous filter
   - Assign to KioskController

4. **Add Scripts**:
   - Create empty GameObject → add scripts:
     - InferenceService
     - FilterManager
     - KioskController
   - Create GameObject → add CameraCapture
   - Create GameObject → add FrameRenderer

5. **Wire up in Inspector**:
   - KioskController → assign Camera, FrameRenderer, Buttons
   - FrameRenderer → assign RawImage for display

### Build Settings

1. **File → Build Settings**
2. **Platform**: PC, Mac & Linux Standalone
3. **Architecture**: x64 only
4. **Resolution**: 1280×720 or 1920×1080 (fullscreen)
5. **Graphics API**: DirectX 12

## Running the Kiosk

### Development (Editor)

```
File → Open Scenes/LiveFilter.unity
Play → F5
```

**Controls**:
- **Left/Q**: Previous filter
- **Right/E**: Next filter
- **Space**: Capture still
- **Esc**: Quit

### Standalone Build

```
File → Build and Run
→ Select folder to build
→ Unity builds Kiosk.exe
```

**Deployment**:
1. Build game
2. Copy DLL to build folder: `Kiosk_Data/Plugins/x86_64/`
3. Copy config: `Kiosk_Data/StreamingAssets/config/`
4. Run `Kiosk.exe` or create shortcut

## Configuration

### filters.json

Located in `Assets/StreamingAssets/config/` (or root):

```json
[
  {
    "id": 0,
    "name": "dreamy",
    "tensorrt_engine": "models/tensorrt/dreamy/engine.trt",
    "prompt": "beautiful dreamy soft portrait...",
    ...
  },
  ...
]
```

KioskController loads this at startup.

## Performance Tips

1. **Kiosk Mode**: Launch with `-kiosk` flag for fullscreen
   ```bash
   Kiosk.exe -kiosk
   ```

2. **GPU Priority**: Set to high-performance in Windows GPU settings

3. **Disable Vsync** (optional, for max FPS):
   - Edit → Project Settings → Quality
   - Uncheck "VSync Count"

4. **Target FPS**:
   - Application.targetFrameRate = 30 (or 60)
   - Balances CPU usage vs responsiveness

## Troubleshooting

### DLL Not Found
- Check that `InferenceEngine.dll` is in `Assets/Plugins/x86_64/`
- Select DLL in Unity, set Platform = Windows, Architecture = x64

### Camera Not Working
- Check webcam permissions (Windows → Settings → Privacy)
- Try different camera device in CameraCapture

### Low FPS
- Check Profiler (Window → Analysis → Profiler)
- Look for GPU bottleneck or CPU spike

### Config File Not Found
- Place `filters.json` in `Assets/StreamingAssets/config/`
- Or set absolute path in KioskController

## Extending the Kiosk

### Add Photo Booth Mode
1. Create PhotoBooth.unity scene
2. Add capture UI (preview, confirm, save buttons)
3. Call `InferenceService.CaptureStill()` for high-quality output
4. Save to `captures/` folder

### Add Guest Wall Display
1. Create GuestWallScene.unity
2. Add display for second monitor
3. Use networked data or local SQLite for guest entries
4. Auto-update UI when entries are added

### Custom Shaders & Effects
1. Create custom shader for post-processing
2. Apply to FrameDisplay material
3. Examples: distortion, bloom, chromatic aberration

## Debugging

### Unity Editor Console
- Watch for errors from InferenceService
- Check DLL initialization messages

### DLL Error Messages
```csharp
string error = InferenceService.Instance.GetLastError(); // (not exposed, but in code)
```

### Performance Profiling
- Window → Analysis → Profiler
- Monitor GPU, CPU, memory usage per frame

## Known Limitations

- Camera must support 640×480 resolution
- DLL output is 512×512 RGB24
- Single GPU context (no multi-GPU support)
- Requires RTX 4080/4090 for target 30+ FPS

## Next Steps

1. Build and test in editor
2. Add PhotoBooth scene with capture flow
3. Add GuestWall secondary display
4. Package as standalone executable
5. Deploy to kiosk hardware
