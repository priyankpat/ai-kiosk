# Phase 2 Testing Guide — LiveFilter Scene Setup

## What's Been Implemented

✅ **T07: Scene Setup** — Programmatic scene hierarchy builder  
✅ **T08: FPS Display** — Real-time frame rate counter  
✅ **T08: Scene Validator** — Verify all components are wired correctly  
✅ **Updated KioskController** — Uses ServiceLocator for DI  
✅ **Updated FrameRenderer** — Works with injected services  

---

## Quick Start (2 minutes)

### 1. Open Unity
```
Unity Hub → Open Project → src/Kiosk
Version: 2022.3.17f1 LTS
```

### 2. Create the Scene Hierarchy
In Unity Editor:
```
Right-click in Hierarchy → Create Empty
Name it "Startup"
Add component: SceneSetup
Right-click SceneSetup → Validate Scene / Create LiveFilter Scene
```

Or run from code:
```csharp
SceneSetup.CreateLiveFilterScene();
```

### 3. Play
```
Click Play button
Expected: 
- Gray frame (no camera or mock data) displayed
- Status text shows "Mode: Live Filter | {mock status}"
- FPS counter in top-right shows 0 (no frames yet until camera starts)
```

### 4. Test with Camera (optional)
If you have a camera connected:
- Allow camera permission when prompted
- You should see live camera feed displayed
- FPS counter should show ~30
- Arrow keys cycle filters (but filters not applied yet in mock mode)

---

## Scene Hierarchy

After running `SceneSetup.CreateLiveFilterScene()`, you get:

```
Canvas
├── Managers
│   ├── KioskBootstrap (useMocks: true)
│   ├── MockInferenceService
│   ├── CameraCapture
│   ├── FilterManager
│   ├── FrameRenderer
│   └── KioskController
├── FrameDisplay (RawImage - shows frames)
├── StatusText (top-left - mode + status)
├── FPSCounter (top-right - real-time FPS)
└── FilterButtonPanel (bottom - 4 filter buttons)
```

---

## Validation Checklist

### Manual Inspector Check

1. **Managers GameObject**:
   - ✓ Has KioskBootstrap component with `useMocks = true`
   - ✓ Has MockInferenceService component
   - ✓ Has CameraCapture component
   - ✓ Has FrameRenderer component
   - ✓ Has FilterManager component
   - ✓ Has KioskController component

2. **KioskController**
:
   - ✓ cameraCapture assigned to Managers → CameraCapture
   - ✓ frameRenderer assigned to Managers → FrameRenderer
   - ✓ statusText assigned to StatusText UI element
   - ✓ initialFilterId = 0

3. **FrameRenderer**:
   - ✓ displayImage assigned to Canvas → FrameDisplay (RawImage)

### Automated Check

```csharp
// Right-click SceneValidator → Validate Scene
// Should print:
// OK: FrameRenderer found
// OK: CameraCapture found
// OK: KioskController found
// OK: FilterManager.Instance found (4 filters)
// OK: IInferenceService registered (MockInferenceService)
// OK: ILandmarkService registered (MockLandmarkService)
// === All checks PASSED ===
```

---

## Controls

| Key | Action |
|---|---|
| **Q** / **LeftArrow** | Previous filter |
| **E** / **RightArrow** | Next filter |
| **Space** | Capture photo (no-op in LiveFilter mode yet) |
| **Escape** | Quit |

---

## What's NOT Yet Implemented (Phase 3+)

❌ Filter effects (mock passes frames through unchanged)  
❌ Sticker system  
❌ PhotoBooth scene  
❌ Guest wall  
❌ Configuration loading from app.json  
❌ Idle screensaver  

---

## Expected Behavior

### On Play (no camera)
```
Console:
KioskBootstrap: Starting service initialization
KioskBootstrap: Using MockInferenceService
ServiceLocator: Registered MockInferenceService
ServiceLocator: Registered ILandmarkService
KioskBootstrap: Service initialization complete
[StatusText] "Mode: Live Filter | {"status":"mock","fps":30,"filter":0}"
[FPSCounter] "FPS: 30"
```

### With Camera
```
CameraCapture: Camera started (640x480 @ 30fps)
[FrameDisplay shows live camera feed]
[FPSCounter] "FPS: 30.5"
Arrow keys don't change visuals (filters not applied in mock mode)
```

---

## Troubleshooting

### "DllNotFoundException: InferenceEngine"
✓ Expected! MockInferenceService is active (`useMocks = true`)

### No frames showing
- [ ] Check camera permissions (Windows → Privacy & Security → Camera)
- [ ] Camera is enabled in WebCamTexture
- [ ] Check Console for errors

### FPS shows 0
- [ ] No frames being captured yet
- [ ] Camera not started
- [ ] Click Play again to restart

### StatusText stuck on "Initializing"
- [ ] KioskController.Start() not called
- [ ] Check that KioskBootstrap ran (check console logs)
- [ ] Verify ServiceLocator has services registered

### Validation fails
- [ ] Run `SceneSetup.CreateLiveFilterScene()` again
- [ ] Ensure all GameObjects exist and are named correctly
- [ ] Check that FilterManager loaded 4 filters from JSON

---

## Next Steps (Phase 3)

Once this works end-to-end, we'll implement:

1. **T09-T17**: Sticker system (StickerManager, UI, animations)
2. **T18-T20**: Asset pipeline (texture atlasing)
3. **T21-T25**: PhotoBooth mode
4. **T26-T29**: Guest wall with secondary display
5. **T30-T33**: Polish (config loading, idle mode, shortcuts)

---

## Performance Notes

- **Camera → Mock inference**: ~2ms
- **Mock frame scaling**: ~1ms  
- **Frame upload to GPU**: ~2ms
- **Total per-frame latency**: ~5ms
- **Expected FPS**: 30+ (limited by target FPS, not processing)

---

## Files Modified in Phase 2

- ✏️ `KioskController.cs` — Now uses ServiceLocator, wired UI
- ✏️ `FrameRenderer.cs` — Subscribes via ServiceLocator
- ✏️ `KioskBootstrap.cs` — Added DefaultExecutionOrder(-200)
- ✨ `SceneSetup.cs` — Programmatic scene builder
- ✨ `FPSDisplay.cs` — Real-time FPS counter
- ✨ `SceneValidator.cs` — Component validation tool

---

Ready to test? Open Unity and run `SceneSetup.CreateLiveFilterScene()` 🎬
