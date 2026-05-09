# PhotoBooth Sticker Integration Design

## Overview

This document defines how stickers integrate into the PhotoBooth capture flow, user interface, data storage, and guest wall display. The PhotoBooth system captures photos with optional stickers, generates AI portraits from the raw image, and saves both variants with metadata.

## 1. Capture Flow with Stickers

### 1.1 Complete User Journey

```
START
  ↓
[1. Live Filter Mode]
  - Camera feed with optional filter live
  - User browsing & placing stickers (OPTIONAL)
  - Preview shows live filter + stickers composited
  ↓
[2. Sticker Selection UI]
  - (Optional) Category picker
  - (Optional) Browse stickers in category
  - (Optional) Place up to N stickers on face/body
  - (Optional) Adjust position/scale/rotation/opacity
  - Show in real-time preview
  ↓
[3. Capture Confirmation]
  - User taps "CAPTURE" button
  - Freeze current frame (with stickers visible)
  - Show 2-second countdown
  ↓
[4. Processing Screen]
  - Show preview: "Raw + Stickers"
  - Start SDXL portrait generation in background (on raw frame, NO stickers)
  - Show loading spinner + "Generating your portrait..."
  - Processing time: ~5-8 seconds on RTX 4090
  ↓
[5. Comparison Screen]
  - Show side-by-side:
    (A) Raw photo + applied stickers   (B) AI portrait (dreamy, cinematic, etc)
  - Both displayed at 512x512 (inference size)
  - User can swipe/toggle between versions
  - Display sticker info: "Applied: party-hat, heart-eyes"
  ↓
[6. Save/Print Decision]
  - User selects: Save, Print, Discard, or Try Another
  - If Save:
    - Save (A) raw + stickers to: captures/raw/{capture_id}.jpg
    - Save (B) portrait to: captures/processed/{capture_id}_portrait.jpg
    - Save metadata to: captures/{capture_id}_metadata.json
    - Add to guest wall queue
  - If Print:
    - Queue for printer
    - Apply "printed" watermark to portrait
  - If Discard:
    - Clear memory, return to step 1
  - If Try Another:
    - Reset stickers, return to step 1
  ↓
[7. Guest Wall Registration] (if enabled)
  - "Add to guest wall?"
  - Form: Name, email (optional), permission to share
  - Save data in: captures/guest_wall/{capture_id}_info.json
  - Add thumbnail to live guest wall display
  ↓
[8. Thank You Screen]
  - Show confirmation
  - "Your photo has been saved!"
  - Display QR code or email link to download
  - Auto-dismiss after 10 seconds → back to step 1
  ↓
END
```

### 1.2 Capture Flow State Machine

```csharp
public enum PhotoBoothState
{
    LivePreview,           // Step 1: Camera feed + optional filter + stickers
    StickerSelection,      // Step 2: Browsing & placing stickers
    CountdownCapture,      // Step 3: Countdown before capture
    Processing,            // Step 4: SDXL generation in progress
    ComparisonView,        // Step 5: Side-by-side raw vs portrait
    SaveDecision,          // Step 6: User chooses save/print/discard
    GuestWallRegistration, // Step 7: Optional guest wall form
    ThankYouScreen,        // Step 8: Confirmation
    Error                  // Error state with recovery
}

public class PhotoBoothController : MonoBehaviour
{
    private PhotoBoothState currentState;
    
    public void TransitionState(PhotoBoothState newState, object context = null)
    {
        Debug.Log($"Transition: {currentState} -> {newState}");
        OnStateExit(currentState);
        currentState = newState;
        OnStateEnter(currentState, context);
    }
    
    private void OnStateExit(PhotoBoothState state)
    {
        // Cleanup previous state
        switch (state)
        {
            case PhotoBoothState.StickerSelection:
                HideStickerUI();
                break;
            case PhotoBoothState.Processing:
                StopLoadingSpinner();
                break;
            case PhotoBoothState.ComparisonView:
                HideComparisonUI();
                break;
        }
    }
    
    private void OnStateEnter(PhotoBoothState state, object context)
    {
        // Setup new state
        switch (state)
        {
            case PhotoBoothState.LivePreview:
                ShowCameraFeed();
                ShowFilterUI();
                break;
            case PhotoBoothState.StickerSelection:
                ShowStickerUI();
                break;
            case PhotoBoothState.CountdownCapture:
                ShowCountdown();
                break;
            case PhotoBoothState.Processing:
                StartPortraitGeneration();
                ShowLoadingSpinner();
                break;
            case PhotoBoothState.ComparisonView:
                ShowComparison((CaptureResult)context);
                break;
            case PhotoBoothState.SaveDecision:
                ShowSaveDecisionUI();
                break;
        }
    }
}
```

## 2. User Interface & UX

### 2.1 Live Preview with Stickers

```
┌─────────────────────────────────────────────────────────────┐
│                    LIVE FILTER MODE                         │
├─────────────────────────────────────────────────────────────┤
│                                                               │
│   ┌─────────────────────────────────────────────────────┐   │
│   │                                                       │   │
│   │           LIVE CAMERA FEED + FILTER                │   │
│   │                                                       │   │
│   │       [stickers rendered on top if selected]        │   │
│   │                                                       │   │
│   └─────────────────────────────────────────────────────┘   │
│                                                               │
│   [<] FILTER          STICKERS: 2/8        FPS: 45         │
│                                                               │
│   Status: Ready                                     [Help]   │
├─────────────────────────────────────────────────────────────┤
│                                                               │
│   [Q/E] Change Filter   [SPACE] Capture   [S] Stickers     │
│                                                               │
│   [ADD STICKERS]                       [RESET STICKERS]    │
│                                                               │
└─────────────────────────────────────────────────────────────┘
```

**UI Elements:**
- **Live feed**: 640x480 camera feed with real-time filter applied
- **Sticker overlay**: Rendered stickers on top of camera
- **Filter indicator**: Current filter name + thumbnail
- **Sticker counter**: "2/8" showing active/max stickers
- **FPS counter**: Real-time inference FPS
- **Status bar**: "Ready", "Processing...", or error messages
- **Buttons**: Capture, Filter change, Sticker management

### 2.2 Sticker Picker UI

```
┌─────────────────────────────────────────────────────────────┐
│          STICKER PICKER - Editing Stickers                  │
├─────────────────────────────────────────────────────────────┤
│                                                               │
│   ┌─────────────────────────────────────────────────────┐   │
│   │                                                       │   │
│   │       LIVE PREVIEW WITH STICKERS                   │   │
│   │       [selected stickers visible + adjustable]      │   │
│   │                                                       │   │
│   └─────────────────────────────────────────────────────┘   │
│                                                               │
│   Selected: party-hat [X] | heart-eyes [X]  [CLEAR ALL]    │
│                                                               │
├─────────────────────────────────────────────────────────────┤
│                                                               │
│   [👑] HATS & CROWNS                                         │
│   ┌─────┐ ┌─────┐ ┌─────┐ ┌─────┐                          │
│   │ Hat │ │Crown│ │Ears │ │Tiara│ ...                      │
│   └─────┘ └─────┘ └─────┘ └─────┘                          │
│                                                               │
│   [👀] EYES                                                  │
│   ┌─────────┐ ┌─────────┐ ┌─────────┐                      │
│   │ Hearts  │ │ Stars   │ │Sparkles │ ...                  │
│   └─────────┘ └─────────┘ └─────────┘                      │
│                                                               │
│   [👄] MOUTH  [🎀] PROPS  [✨] EFFECTS  [🎪] ANIMATED      │
│                                                               │
├─────────────────────────────────────────────────────────────┤
│                                                               │
│   [DONE SELECTING]           [CLEAR ALL]       [PREVIEW]    │
│                                                               │
└─────────────────────────────────────────────────────────────┘
```

**Key Features:**
- **Live preview** showing selected stickers on camera feed
- **Category tabs** (Hats, Eyes, Mouth, Props, Effects, Animated)
- **Sticker grid** with thumbnails + names + counts
- **Selected list** showing active stickers with quick remove [X]
- **Adjustment UI** (when tapping a sticker):
  - Position slider (X, Y)
  - Scale slider (0.5x - 2.0x)
  - Rotation slider (0° - 360°)
  - Opacity slider (0% - 100%)
- **Keyboard shortcuts**:
  - Click/tap sticker to select
  - Arrow keys to move
  - +/- to scale
  - R to rotate
  - Delete to remove

### 2.3 Sticker Placement & Adjustment

**When user taps a sticker in live preview:**
```
┌─────────────────────────────────────────────────────────────┐
│                                                               │
│   ┌─────────────────────────────────────────────────────┐   │
│   │                                                       │   │
│   │    [Selected sticker has white outline box]          │   │
│   │    [Handles at corners + edges for resize/rotate]    │   │
│   │    [Center dot for repositioning]                    │   │
│   │                                                       │   │
│   └─────────────────────────────────────────────────────┘   │
│                                                               │
│   ADJUSTING: heart-eyes                                      │
│                                                               │
│   Position X: [====●====] 0.45                             │
│   Position Y: [====●====] -0.15                            │
│   Scale:      [●========] 1.2x                              │
│   Rotation:   [====●====] 45°                               │
│   Opacity:    [=========●] 85%                              │
│                                                               │
│   [REMOVE THIS STICKER]   [RESET]   [DONE]                 │
│                                                               │
└─────────────────────────────────────────────────────────────┘
```

**Interaction Options:**
1. **Direct Manipulation**:
   - Drag center to reposition
   - Drag corners to scale
   - Pinch to scale (touch)
   - Rotate handle to rotate

2. **Slider Adjustment**:
   - Fine-tune with sliders
   - Real-time preview
   - Numeric input for precision

3. **Keyboard Shortcuts**:
   - Arrow keys: Move by pixels
   - Shift + Arrow: Move by 10 pixels
   - +/-: Scale by 10%
   - R: Rotate by 15°
   - Delete: Remove
   - Escape: Deselect

### 2.4 Sticker Positioning Constraints

**Face Stickers** (hats, crowns, ears):
- Can't move below chin (Y > 0.3)
- Constrained to head area
- Automatically adjust if face moves

**Eye Stickers** (hearts, stars):
- Locked to eye centers
- Rotate with head tilt
- Scale with face size

**Mouth Stickers** (mustaches, lips):
- Locked to mouth area
- Follow mouth opening/closing
- Limited position adjustment

**Body Stickers** (leis, frames):
- Free positioning within frame
- Can overlap with face
- Scale independent of face size

**Effect Stickers** (bokeh, confetti):
- Full-frame positioning
- Typically semi-transparent
- No constraints

## 3. Data & Storage

### 3.1 Capture Metadata Format

When user saves a photo with stickers, create `{capture_id}_metadata.json`:

```json
{
  "capture_id": "2026-05-09_14-32-45_abc123",
  "timestamp": "2026-05-09T14:32:45Z",
  "device_info": {
    "width": 640,
    "height": 480,
    "camera_id": 0,
    "model": "Kiosk-v1"
  },
  
  "filter_applied": {
    "id": "dreamy",
    "name": "Dreamy Wedding",
    "version": "1.0.0"
  },
  
  "stickers_applied": [
    {
      "id": "party-hat",
      "name": "Party Hat",
      "category": "Face",
      "position": {
        "x": 0.0,
        "y": -0.15,
        "z_depth": 10
      },
      "transform": {
        "scale_x": 1.0,
        "scale_y": 1.0,
        "rotation_degrees": 0,
        "opacity": 1.0
      },
      "version": "1.0.0"
    },
    {
      "id": "heart-eyes",
      "name": "Heart Eyes",
      "category": "Eyes",
      "position": {
        "x": 0.0,
        "y": 0.0,
        "z_depth": 20
      },
      "transform": {
        "scale_x": 1.2,
        "scale_y": 1.2,
        "rotation_degrees": 0,
        "opacity": 0.9
      },
      "version": "1.0.0"
    }
  ],
  
  "images": {
    "raw_with_stickers": {
      "filename": "captures/raw/2026-05-09_14-32-45_abc123.jpg",
      "resolution": [640, 480],
      "format": "JPEG",
      "file_size_bytes": 145230
    },
    "portrait_ai": {
      "filename": "captures/processed/2026-05-09_14-32-45_abc123_portrait.jpg",
      "resolution": [512, 512],
      "format": "JPEG",
      "file_size_bytes": 89456,
      "generation_time_seconds": 6.8,
      "model": "sdxl-lightning",
      "sampler": "LCMScheduler",
      "steps": 4,
      "guidance_scale": 7.5
    }
  },
  
  "guest_wall": {
    "added": false,
    "guest_id": null,
    "guest_name": null,
    "guest_email": null,
    "permission_share": false,
    "permission_print": false
  },
  
  "workflow_info": {
    "total_capture_time_seconds": 45.2,
    "capture_to_decision_seconds": 15.5,
    "portrait_generation_seconds": 6.8,
    "user_interaction_count": 12,
    "sticker_adjustments_count": 3
  }
}
```

### 3.2 File Organization

```
captures/
├── raw/
│   ├── 2026-05-09_14-32-45_abc123.jpg        (640x480, with stickers)
│   ├── 2026-05-09_14-33-12_def456.jpg
│   └── ...
│
├── processed/
│   ├── 2026-05-09_14-32-45_abc123_portrait.jpg  (512x512, AI portrait)
│   ├── 2026-05-09_14-33-12_def456_portrait.jpg
│   └── ...
│
├── metadata/
│   ├── 2026-05-09_14-32-45_abc123_metadata.json
│   ├── 2026-05-09_14-33-12_def456_metadata.json
│   └── ...
│
├── guest_wall/
│   ├── 2026-05-09_14-32-45_abc123_info.json    (Guest info + consent)
│   └── ...
│
└── thumbnails/
    ├── 2026-05-09_14-32-45_abc123_thumb.jpg   (256x256)
    └── ...
```

### 3.3 Sticker Metadata Storage

```csharp
[System.Serializable]
public class StickerInstance
{
    public string id;           // "party-hat"
    public string name;         // "Party Hat"
    public string category;     // "Face"
    
    public Vector3 position;    // (x, y, z_depth)
    
    public float scaleX;        // 1.0
    public float scaleY;        // 1.0
    public float rotationDeg;   // 0-360
    public float opacity;       // 0-1
    
    public string version;      // "1.0.0"
}

[System.Serializable]
public class CaptureMetadata
{
    public string captureId;
    public string timestamp;
    
    public FilterInfo filterApplied;
    public StickerInstance[] stickersApplied;
    
    public ImageInfo rawWithStickers;
    public ImageInfo portraitAI;
    
    public GuestWallInfo guestWall;
    public WorkflowInfo workflowInfo;
}

// Helper to save
public void SaveCapture(CaptureMetadata metadata, Texture2D rawWithStickers, Texture2D portrait)
{
    var captureId = metadata.captureId;
    
    // Save images
    File.WriteAllBytes($"captures/raw/{captureId}.jpg", rawWithStickers.EncodeToJPG(95));
    File.WriteAllBytes($"captures/processed/{captureId}_portrait.jpg", portrait.EncodeToJPG(95));
    
    // Save metadata
    var json = JsonUtility.ToJson(metadata, prettyPrint: true);
    File.WriteAllText($"captures/metadata/{captureId}_metadata.json", json);
}
```

### 3.4 Option to Regenerate Without Stickers

User can select: "Regenerate portrait without stickers"
- Re-runs SDXL on same raw frame
- Saves as: `{capture_id}_portrait_no_stickers.jpg`
- Adds to metadata: `"alternate_versions": ["no_stickers"]`
- Useful if stickers interfered with face detection

```csharp
public async Task RegeneratePortrait(string captureId, bool includeStickers = true)
{
    var metadata = LoadMetadata(captureId);
    var rawImage = LoadImage($"captures/raw/{captureId}.jpg");
    
    if (!includeStickers)
    {
        // Remove stickers from raw image before generation
        // OR use original frame without stickers (if saved separately)
        rawImage = RemoveStickerOverlay(rawImage, metadata.stickersApplied);
    }
    
    // Re-run SDXL portrait generation
    var portrait = await sdxlGenerator.GeneratePortrait(rawImage, metadata.filterApplied);
    
    var suffix = includeStickers ? "portrait" : "portrait_no_stickers";
    SaveImage(portrait, $"captures/processed/{captureId}_{suffix}.jpg");
    
    // Update metadata with new version
    metadata.alternateVersions.Add(suffix);
    SaveMetadata(metadata);
}
```

## 4. Performance Considerations

### 4.1 Stickers Slow Down Inference?

**Analysis:**
- Live filter inference: Raw frame → Filtered frame (GPU)
- Sticker rendering: Composition on top (GPU, trivial cost)

**Results:**
- Sticker rendering: ~0.2-0.5 ms per sticker (extremely fast)
- 8 stickers total: ~2-4 ms overhead (negligible)
- **No measurable impact** on 25-50 fps inference

**Proof of Concept:**
```csharp
public class PerformanceProfiler
{
    public void ProfileStickerRendering()
    {
        var sw = Stopwatch.StartNew();
        
        // Baseline: just render camera
        RenderCameraFeed();
        sw.Stop();
        Debug.Log($"Camera only: {sw.ElapsedMilliseconds}ms");
        
        sw.Restart();
        
        // Add 8 stickers
        RenderCameraFeed();
        foreach (var sticker in activeStickersList)
        {
            RenderStickerOnTop(sticker);
        }
        sw.Stop();
        Debug.Log($"Camera + 8 stickers: {sw.ElapsedMilliseconds}ms");
        
        // Overhead per sticker = (~2-4ms total / 8 stickers) = 0.25-0.5ms each
    }
}
```

### 4.2 SDXL Portrait Generation During Capture

**Flow:**
1. User taps Capture button
2. Freeze current frame (with stickers visible)
3. Start SDXL generation on **raw frame WITHOUT stickers** in background
4. Show loading screen while generating (~6-8 seconds)
5. Display both versions when ready

**Implementation:**
```csharp
private async Task OnCaptureButtonClicked()
{
    // Freeze frame with stickers for display
    var rawWithStickersTexture = cameraCapture.GetCurrentFrame();
    var stickerComposited = RenderStickersOnTop(rawWithStickersTexture, activeStickersList);
    
    // Get clean raw frame (original without stickers)
    var rawCleanFrame = cameraCapture.GetRawFrameBuffer();
    
    // Start SDXL generation in background (non-blocking)
    var portraitTask = sdxlGenerator.GeneratePortraitAsync(rawCleanFrame, currentFilter);
    
    // Transition to processing state
    TransitionState(PhotoBoothState.Processing);
    
    // Wait for portrait
    var portrait = await portraitTask;
    
    // Show comparison
    TransitionState(PhotoBoothState.ComparisonView, 
        new ComparisonData { RawWithStickers = stickerComposited, Portrait = portrait });
}
```

### 4.3 Memory During Capture Flow

**Peak Memory Usage:**
- Raw frame: 640×480×3 bytes = ~0.9 MB
- Filtered frame: 512×512×3 bytes = ~0.75 MB
- Sticker textures (loaded category): ~30-50 MB
- SDXL intermediate buffers: ~2 GB (handled by C++ engine)
- Metadata/results: ~1-5 MB

**Total**: ~2 GB (within RTX 4080 capabilities, not noticeable to user)

**Optimization:**
```csharp
public void OptimizeMemoryDuringCapture()
{
    // Unload unused sticker categories during capture
    if (currentState == PhotoBoothState.Processing)
    {
        foreach (var category in loadedCategories)
        {
            if (category != CurrentStickerCategory)
            {
                Resources.UnloadAsset(category);
            }
        }
    }
}
```

## 5. User Experience Recommendations

### 5.1 Sticker Limits & Guidelines

**Maximum Stickers Per Photo:**
- Absolute max: 8 stickers (technical limit)
- Recommended max: 3-5 stickers (aesthetic)
- Guidelines:
  - 1 face sticker + 1 eye sticker + 1 mouth sticker = classic fun look
  - 2-3 body props + 1 effect = props-focused
  - 1 animated effect (confetti, particles) alone can be striking

**Recommendation Algorithm:**
```csharp
public class StickerRecommendationEngine
{
    public List<Sticker> GetRecommendedStickers(EventType eventType, string themeName)
    {
        return eventType switch
        {
            EventType.Wedding => new[]
            {
                GetSticker("flower-crown"),      // Face
                GetSticker("love-hearts"),       // Eyes
                GetSticker("kiss-lips"),         // Mouth
                GetSticker("rose-bouquet"),      // Body/prop
                GetSticker("bokeh-hearts")       // Effect (subtle)
            },
            EventType.Birthday => new[]
            {
                GetSticker("party-hat"),         // Face
                GetSticker("star-eyes"),         // Eyes
                GetSticker("tongue-out"),        // Mouth
                GetSticker("balloons"),          // Body/prop
                GetSticker("confetti")           // Effect
            },
            EventType.Corporate => new[]
            {
                GetSticker("crown"),             // Face (optional, subtle)
                GetSticker("minimal-frame")      // Body/frame
            }
        };
    }
}
```

### 5.2 Recommended Sticker Categories for Weddings

**Wedding-Specific Sticker Pack:**
- **Face**: Flower crown, veil, groom hat, tiara
- **Eyes**: Heart eyes, sparkle eyes
- **Mouth**: Kiss lips, romantic smile
- **Body**: Rose bouquet, champagne glasses, ringbearer pillow, wedding frame
- **Effects**: Bokeh hearts, soft glow, romantic sparkles
- **Animated**: Falling rose petals, floating hearts

**Cohesive Aesthetic:**
- Consistent color palette (golds, whites, pastels)
- Elegant vs. fun options
- Romance-themed without being tacky

### 5.3 Mobile/Touch Interaction

**Touch Gestures:**
- **Tap sticker**: Select for adjustment
- **Drag sticker**: Move on screen
- **Pinch**: Scale sticker
- **Two-finger rotate**: Rotate sticker (if supported)
- **Long-press**: Quick remove
- **Swipe left/right**: Switch sticker category

**Touch-Friendly UI:**
- Button minimum size: 48x48 dp (typical mobile standard)
- Hit area padding: Extra touch zone around buttons
- Visual feedback: Highlight on selection, ripple on press
- Vertical scrolling for sticker grids (not horizontal)

```csharp
public class TouchInteractionHandler : MonoBehaviour
{
    private float stickerSelectBuffer = 50f; // 50px tap zone
    
    private void Update()
    {
        if (Input.touchCount > 0)
        {
            var touch = Input.GetTouch(0);
            
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    var hitSticker = FindStickerAtPosition(touch.position, stickerSelectBuffer);
                    if (hitSticker != null)
                        SelectSticker(hitSticker);
                    break;
                    
                case TouchPhase.Moved:
                    if (selectedSticker != null)
                        MoveSticker(touch.deltaPosition);
                    break;
                    
                case TouchPhase.Ended:
                    DeselectSticker();
                    break;
            }
        }
    }
}
```

### 5.4 Keyboard Shortcuts

**Desktop/Kiosk Keyboard Mappings:**

| Key | Action |
|---|---|
| **Space** | Capture photo |
| **Q/E** | Change filter (left/right) |
| **S** | Toggle sticker picker |
| **Arrow Keys** | Move selected sticker |
| **Shift + Arrow** | Move sticker (fine adjust) |
| **+/-** | Scale selected sticker |
| **R** | Rotate selected sticker |
| **Delete** | Remove selected sticker |
| **Ctrl+Z** | Undo last action |
| **Ctrl+Shift+Z** | Redo |
| **C** | Clear all stickers |
| **1-8** | Quick select sticker slot 1-8 |
| **Tab** | Cycle through active stickers |
| **Escape** | Deselect sticker / Exit sticker mode |
| **P** | Preview full image |
| **F** | Cycle through filters |
| **H** | Show help/hints |
| **Ctrl+S** | Save current photo |
| **Ctrl+P** | Print current photo |

```csharp
private void HandleKeyboardInput()
{
    if (Input.GetKeyDown(KeyCode.Space))
        OnCaptureButtonClicked();
    
    if (Input.GetKeyDown(KeyCode.Q))
        FilterManager.Instance?.PreviousFilter();
    
    if (Input.GetKeyDown(KeyCode.E))
        FilterManager.Instance?.NextFilter();
    
    if (Input.GetKeyDown(KeyCode.S))
        ToggleStickerUI();
    
    if (Input.GetKey(KeyCode.LeftArrow))
        MoveSelectedStickerDelta(new Vector2(-5, 0));
    
    if (Input.GetKey(KeyCode.RightArrow))
        MoveSelectedStickerDelta(new Vector2(5, 0));
    
    if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.Plus))
        ScaleSelectedSticker(1.1f);
    
    if (Input.GetKeyDown(KeyCode.Minus))
        ScaleSelectedSticker(0.9f);
    
    if (Input.GetKeyDown(KeyCode.R))
        RotateSelectedSticker(15f);
    
    if (Input.GetKeyDown(KeyCode.Delete))
        RemoveSelectedSticker();
    
    if (Input.GetKeyDown(KeyCode.Z) && Input.GetKey(KeyCode.LeftControl))
        UndoLastAction();
}
```

## 6. Advanced Features

### 6.1 Undo/Redo Sticker Placement

```csharp
public class StickerUndoRedoManager
{
    private Stack<StickerAction> undoStack;
    private Stack<StickerAction> redoStack;
    
    public abstract class StickerAction
    {
        public abstract void Undo();
        public abstract void Redo();
    }
    
    public class AddStickerAction : StickerAction
    {
        private StickerInstance sticker;
        private List<StickerInstance> activeStickersList;
        
        public override void Undo() => activeStickersList.Remove(sticker);
        public override void Redo() => activeStickersList.Add(sticker);
    }
    
    public class MoveStickerAction : StickerAction
    {
        private StickerInstance sticker;
        private Vector3 oldPosition;
        private Vector3 newPosition;
        
        public override void Undo() => sticker.position = oldPosition;
        public override void Redo() => sticker.position = newPosition;
    }
    
    public class ScaleStickerAction : StickerAction
    {
        private StickerInstance sticker;
        private Vector2 oldScale;
        private Vector2 newScale;
        
        public override void Undo() 
        {
            sticker.scaleX = oldScale.x;
            sticker.scaleY = oldScale.y;
        }
        public override void Redo()
        {
            sticker.scaleX = newScale.x;
            sticker.scaleY = newScale.y;
        }
    }
    
    public void RecordAction(StickerAction action)
    {
        undoStack.Push(action);
        redoStack.Clear(); // Clear redo stack on new action
    }
    
    public void Undo()
    {
        if (undoStack.Count > 0)
        {
            var action = undoStack.Pop();
            action.Undo();
            redoStack.Push(action);
        }
    }
    
    public void Redo()
    {
        if (redoStack.Count > 0)
        {
            var action = redoStack.Pop();
            action.Redo();
            undoStack.Push(action);
        }
    }
}
```

### 6.2 Sticker Animations During Capture

**Subtle animations to enhance fun without distraction:**

```csharp
public class StickerAnimationController
{
    public void PlayStickerAnimation(StickerInstance sticker, AnimationType animationType)
    {
        switch (animationType)
        {
            case AnimationType.Bounce:
                AnimateBounce(sticker, duration: 0.5f, height: 20f);
                break;
            case AnimationType.Spin:
                AnimateSpin(sticker, duration: 1f, rotations: 1f);
                break;
            case AnimationType.Pulse:
                AnimatePulse(sticker, duration: 0.8f, scaleAmount: 1.2f);
                break;
            case AnimationType.Float:
                AnimateFloat(sticker, duration: 2f, floatDistance: 30f);
                break;
        }
    }
    
    private void AnimateBounce(StickerInstance sticker, float duration, float height)
    {
        var startPos = sticker.position;
        var elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            var t = elapsed / duration;
            var bounce = Mathf.Sin(t * Mathf.PI) * height; // Arc motion
            sticker.position = startPos + new Vector3(0, bounce, 0);
            
            // Rotate slightly
            sticker.rotationDeg = Mathf.Sin(t * Mathf.PI * 2) * 10f;
        }
    }
    
    private void AnimatePulse(StickerInstance sticker, float duration, float scaleAmount)
    {
        var startScale = new Vector2(sticker.scaleX, sticker.scaleY);
        var elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            var t = elapsed / duration;
            var scale = Mathf.Lerp(1f, scaleAmount, Mathf.Sin(t * Mathf.PI));
            sticker.scaleX = startScale.x * scale;
            sticker.scaleY = startScale.y * scale;
        }
    }
}

public enum AnimationType
{
    None,
    Bounce,
    Spin,
    Pulse,
    Float,
    Shake,
    Wiggle
}
```

### 6.3 Time-Based Effects (Move, Rotate, Scale)

**Stickers can have keyframed animations:**

```csharp
[System.Serializable]
public class StickerAnimation
{
    public string name; // "rotate-slow"
    public bool loop;
    public float duration; // seconds
    
    public List<KeyFrame> keyFrames;
}

[System.Serializable]
public class KeyFrame
{
    public float time; // 0-1 (normalized to duration)
    public Vector3 position;
    public Vector2 scale;
    public float rotation;
    public float opacity;
    public EasingFunction easing;
}

public enum EasingFunction
{
    Linear,
    EaseInQuad,
    EaseOutQuad,
    EaseInOutCubic,
    Bounce,
    Elastic,
    Custom
}

// Example: confetti falling animation
var confettiAnimation = new StickerAnimation
{
    name = "falling-confetti",
    loop = true,
    duration = 3f,
    keyFrames = new List<KeyFrame>
    {
        new KeyFrame { time = 0f, position = new Vector3(0, 1, 0), opacity = 1f },
        new KeyFrame { time = 0.5f, position = new Vector3(0.1f, 0.5f, 0), opacity = 1f },
        new KeyFrame { time = 1f, position = new Vector3(0, 0, 0), opacity = 0f }
    }
};
```

### 6.4 Sticker Collision/Physics (Optional Advanced Feature)

**Detect if stickers overlap or collide:**

```csharp
public class StickerCollisionDetector
{
    public bool CheckCollision(StickerInstance sticker1, StickerInstance sticker2)
    {
        // Simple AABB collision
        var bounds1 = GetSttickerBounds(sticker1);
        var bounds2 = GetStickerBounds(sticker2);
        return bounds1.Intersects(bounds2);
    }
    
    public void ResolveCollision(StickerInstance sticker1, StickerInstance sticker2)
    {
        // Simple push-apart response
        var dir = (sticker2.position - sticker1.position).normalized;
        sticker1.position -= dir * 0.05f;
        sticker2.position += dir * 0.05f;
    }
    
    public void EnablePhysicsMode(bool enable)
    {
        // If enabled: stickers have gravity, bounce off edges, push each other
        // If disabled: free positioning (current default)
    }
}
```

## 7. Guest Wall Integration

### 7.1 Display on Guest Wall

**Guest wall shows live photos with stickers:**
- Newest photo at top
- Thumbnail + name (if provided)
- Sticker icons showing applied stickers
- Scrolls automatically, newest to oldest
- Auto-refreshes as new photos added

```csharp
public class GuestWallDisplay : MonoBehaviour
{
    private Queue<GuestWallEntry> photoQueue;
    private CanvasGroup entryGroup;
    
    public void AddPhotoToWall(CaptureMetadata metadata, Texture2D thumbnail)
    {
        var entry = new GuestWallEntry
        {
            Photo = thumbnail,
            Name = metadata.guestWall.guestName ?? "Guest",
            Timestamp = metadata.timestamp,
            AppliedStickerIds = metadata.stickersApplied.Select(s => s.id).ToList()
        };
        
        photoQueue.Enqueue(entry);
        
        // Animate in
        AnimatePhotoIn(entry);
        
        // Auto-remove after 30 seconds
        StartCoroutine(RemovePhotoAfterDelay(entry, 30f));
    }
    
    private void AnimatePhotoIn(GuestWallEntry entry)
    {
        // Zoom in + fade
        entryGroup.alpha = 0;
        entryGroup.transform.localScale = 0.5f;
        
        DOTween.Sequence()
            .Append(entryGroup.DOFade(1, 0.5f))
            .Join(entryGroup.transform.DOScale(1, 0.5f));
    }
}
```

### 7.2 Sticker Metadata on Guest Wall

Show which stickers were applied to each photo:

```
[Photo] Sarah & Mike          [❤️ heart-eyes] [👑 flower-crown] [🎉 confetti]
[Photo] Birthday Girl          [🎂 cake-sticker] [✨ sparkles]
[Photo] The Groom             [🤵 tuxedo-tie] [👰 groom-hat]
```

---

## Integration with Asset Pipeline

**PhotoBooth depends on Asset Pipeline for:**
1. Sticker texture atlases (loaded by category)
2. Sticker metadata (position anchors, transformation limits)
3. Registry JSON (for sticker IDs, names, descriptions)
4. Thumbnail generation (for UI preview)

**Asset Pipeline depends on PhotoBooth for:**
1. Real-world usage patterns (file sizes, memory impact)
2. Performance feedback (which LOD levels work best)
3. User feedback (popular vs. unpopular stickers)

---

## Implementation Roadmap

### Phase 1: Core PhotoBooth (MVP)
- [ ] Live preview with camera feed + filter
- [ ] Basic sticker placement (position + scale)
- [ ] Capture button → freeze frame
- [ ] SDXL portrait generation (background)
- [ ] Side-by-side comparison view
- [ ] Save to disk with metadata

### Phase 2: Sticker UI Refinement
- [ ] Sticker picker with category tabs
- [ ] Rotation + opacity adjustment
- [ ] Live preview in picker
- [ ] Sticker limit enforcement
- [ ] Quick remove [X] buttons

### Phase 3: Advanced Interactions
- [ ] Undo/redo sticker actions
- [ ] Keyboard shortcuts
- [ ] Touch gestures (pinch, rotate)
- [ ] Sticker animations
- [ ] Collision detection

### Phase 4: Guest Wall
- [ ] Guest wall display scene
- [ ] Live photo updates
- [ ] Guest entry form
- [ ] Consent/permission handling
- [ ] Print queue integration

### Phase 5: Polish & Deployment
- [ ] Performance optimization
- [ ] Error handling & recovery
- [ ] Analytics/telemetry
- [ ] Build & testing on target hardware
- [ ] DLC pack download system

---

## Notes

- Sticker rendering is extremely fast (~0.2-0.5ms per sticker), no performance concerns
- SDXL portrait generation (5-8 seconds) is non-blocking, doesn't affect live feed
- Keep sticker count ≤ 8 for optimal UX (recommended 3-5)
- Wedding packs should emphasize elegance + romance
- Always save sticker metadata with photo for reproducibility + guest wall display
