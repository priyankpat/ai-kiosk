# Unity Kiosk Setup Guide

Complete guide to set up and run the Unity kiosk project.

## Quick Start (5 minutes)

### 1. Install Unity
```
Download: https://unity.com/download
Version: 2022.3.17f1 LTS (or later 2022 LTS)
Platform: Windows x64
```

### 2. Open Project
```
Unity Hub → Open → select src/Kiosk
Wait for import to complete (~2 min)
```

### 3. Copy DLL
```
Copy InferenceEngine.dll
Paste to: src/Kiosk/Assets/Plugins/x86_64/
(Create x86_64 folder if needed)
```

### 4. Run in Editor
```
Double-click Assets/Scenes/LiveFilter.unity
Click Play in Unity Editor
Camera feed should appear on screen
```

## Detailed Setup

### Step 1: Install Unity 2022 LTS

**On Windows**:
1. Go to https://unity.com/download
2. Click "Install Unity Hub"
3. Open Unity Hub
4. Click "Installs" → "Install Editor"
5. Search for "2022.3.17f1"
6. Click Install
7. Wait 10-15 minutes

**Recommended modules**:
- ✅ Windows Build Support (IL2CPP)
- ✅ Visual Studio Community 2022
- ❌ Documentation (optional)

### Step 2: Clone/Setup Project

**From command line**:
```bash
# Navigate to project
cd projects/ai-kiosk/src/Kiosk

# Initialize git (if needed)
git init
```

### Step 3: Add InferenceEngine DLL

**Get the DLL**:
1. Build the C++ project:
   ```powershell
   cd src/InferenceEngine
   cmake -B build -G "Visual Studio 17 2022" -A x64
   cmake --build build --config Release
   # Output: build/bin/InferenceEngine.dll
   ```

2. Copy to Unity project:
   ```powershell
   mkdir -p Assets/Plugins/x86_64
   cp ..\InferenceEngine\build\bin\InferenceEngine.dll Assets/Plugins/x86_64\
   ```

### Step 4: Configure DLL in Unity

1. **Open project in Unity Hub**:
   - Click "Open Project"
   - Select `src/Kiosk`
   - Wait for import

2. **Select DLL**:
   - In Project window: `Assets/Plugins/x86_64/InferenceEngine.dll`
   - In Inspector, set:
     - **Platform**: Windows
     - **Architecture**: x64
     - **Click "Apply"**

3. **Verify**:
   - No red X on the DLL icon
   - Console should have no DLL errors

### Step 5: Setup Scenes

1. **Create LiveFilter Scene**:
   - File → New Scene
   - Name it "LiveFilter"
   - Save to Assets/Scenes/

2. **Add Canvas for UI**:
   - Right-click in Hierarchy → UI → Panel
   - Rename to "Canvas"

3. **Add RawImage for video display**:
   - Right-click Canvas → UI → RawImage
   - Rename to "FrameDisplay"
   - Stretch to fill parent (Layout → Stretch)

4. **Add Game Manager**:
   - Create empty GameObject: "Managers"
   - Add components (via Add Component):
     - InferenceService
     - FilterManager
     - KioskController
     - CameraCapture
     - FrameRenderer

5. **Wire up in Inspector**:
   - **KioskController**:
     - Camera Capture: Managers → CameraCapture
     - Frame Renderer: Managers → FrameRenderer
   - **FrameRenderer**:
     - Display Image: Canvas → FrameDisplay (RawImage)

6. **Save Scene**:
   - Ctrl+S
   - Save as "Assets/Scenes/LiveFilter.unity"

### Step 6: Add Config Files

1. **Create streaming assets folder**:
   ```powershell
   mkdir Assets/StreamingAssets/config
   ```

2. **Copy filters.json**:
   ```powershell
   copy ..\..\models\filters.json Assets/StreamingAssets/config\
   ```

3. **Update KioskController**:
   - In Inspector, set Config Path to: `StreamingAssets/config/filters.json`

### Step 7: Test in Editor

1. **Double-click LiveFilter.unity** to open scene
2. **Click Play button** (or Ctrl+Space)
3. **Expected**:
   - Camera feed appears
   - Status text shows FPS
   - Can use arrow keys to switch filters

**If it fails**:
- Check Console for errors
- Verify DLL exists: Assets/Plugins/x86_64/InferenceEngine.dll
- Check models/filters.json exists
- See Troubleshooting section below

## Build Standalone

### Create Executable

1. **File → Build Settings**
2. **Platform**: PC, Mac & Linux Standalone
3. **Architecture**: x64 only
4. **Resolution**: 1280×720 (fullscreen recommended)
5. **Graphics**: Direct3D 12
6. **Add Scenes**:
   - Click "Add Open Scenes"
   - Should show "Scenes/LiveFilter.unity"
7. **Click "Build and Run"**
8. **Select output folder** (e.g., `build/`)
9. **Wait 5-10 min** for build to complete

### Deploy Build

After build, folder structure:
```
build/
├── Kiosk.exe                 (main executable)
├── Kiosk_Data/
│   ├── Plugins/x86_64/
│   │   └── InferenceEngine.dll    (required!)
│   └── StreamingAssets/
│       └── config/
│           └── filters.json       (required!)
└── UnityCrashHandler64.exe
```

**Run**:
```powershell
build/Kiosk.exe
```

### Deploy to Kiosk Machine

1. **Copy build folder** to kiosk PC
2. **Verify files exist**:
   - Kiosk.exe
   - Kiosk_Data/Plugins/x86_64/InferenceEngine.dll
   - Kiosk_Data/StreamingAssets/config/filters.json
   - models/ folder with engine files
3. **Create shortcut**:
   - Right-click Kiosk.exe → Create Shortcut
   - Move to Desktop
4. **Test**:
   - Double-click shortcut
   - Kiosk should launch fullscreen

## Troubleshooting

### Issue: "InferenceEngine not found"

**Solution**:
1. Check DLL exists: `Assets/Plugins/x86_64/InferenceEngine.dll`
2. Select DLL in Unity
3. In Inspector:
   - CPU: x86_64 ✓
   - OS: Windows ✓
   - Load On Startup ✓
4. Click "Apply"
5. Restart Unity

### Issue: Camera Black / Not Starting

**Solution**:
1. Test camera works in Windows:
   - Settings → Privacy & Security → Camera
   - Check camera is enabled
   - Open Camera app to verify
2. Check permissions:
   - Windows → Settings → Apps → Camera
   - Ensure app has camera access
3. Try different camera in CameraCapture script:
   - Change `useFrontCamera` to true/false

### Issue: "config/filters.json not found"

**Solution**:
1. Verify file exists:
   - `Assets/StreamingAssets/config/filters.json`
2. Or update path in KioskController:
   - Set `configPath = "models/filters.json"`
   - Make sure models folder is accessible

### Issue: Low FPS / Stuttering

**Solution**:
1. Check console for errors (Window → General → Console)
2. Open Profiler (Window → Analysis → Profiler)
3. Look for:
   - GPU spike → inference too slow (upgrade GPU or reduce steps)
   - CPU spike → camera encoding or UI rendering
4. Try:
   - Disable VSync (Project Settings → Quality)
   - Reduce target framerate (Application.targetFrameRate = 30)
   - Reduce canvas complexity

### Issue: DLL Load Failed on Build

**Solution**:
1. Rebuild DLL:
   ```powershell
   cd src/InferenceEngine
   cmake --build build --config Release
   cp build/bin/InferenceEngine.dll ..\..\src/Kiosk/Assets/Plugins/x86_64\
   ```
2. In Unity: Assets → Right-click Plugins → Reimport
3. Rebuild standalone

## Performance Checklist

- [ ] Camera at 30 FPS
- [ ] Live filter display at 25+ FPS
- [ ] Filter switch <500ms
- [ ] No frame drops or stutters
- [ ] GPU usage <80%
- [ ] Memory usage <2GB
- [ ] CPU usage <30%

## Next Steps

### Phase 2B: Expand Scenes

1. **PhotoBooth Scene**:
   - Add "Capture" button
   - Show preview of captured frame
   - Call InferenceService.CaptureStill()
   - Save to captures/ folder

2. **GuestWall Scene**:
   - Display on secondary monitor
   - Show grid of guest photos/messages
   - Update in real-time

### Phase 2C: Add Effects

1. **Particle Effects**:
   - When filter switches
   - When photo captured
   - Custom visual feedback

2. **UI Polish**:
   - Smooth animations
   - Color-coded buttons per filter
   - Status indicators

## Resources

- **Unity Docs**: https://docs.unity.com/
- **C# P/Invoke**: https://docs.microsoft.com/dotnet/fundamentals/runtime-marshaling
- **WebCamTexture**: https://docs.unity.com/ScriptReference/WebCamTexture.html
- **Canvas & UI**: https://docs.unity.com/Manual/UISystem.html

## Support

If you hit issues:
1. Check this guide
2. Search console error message
3. Check UNITY_SETUP.md again
4. Review InferenceService.cs for P/Invoke details
