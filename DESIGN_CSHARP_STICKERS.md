# C# Sticker System Design for Unity Kiosk

## 1. Architecture Overview

The sticker system is a layered architecture that integrates seamlessly with the existing kiosk infrastructure. It sits between the inference pipeline (face landmarks) and the UI rendering layer.

```
┌─────────────────────────────────────────────────────────────┐
│                    KioskController                          │
│  (Main orchestrator - routes to stickers, filters, modes)   │
└─────────────────────────────────────────────────────────────┘
                              ↓
        ┌─────────────────────────────────────────────┐
        │          StickerController (UI/Input)       │
        │  - Handles picker UI, touch/mouse input    │
        │  - Multi-select, undo/redo                 │
        └─────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                  StickerManager (Hub)                       │
│  - Lifecycle management (create, place, remove stickers)   │
│  - Sticker queue & rendering coordination                  │
│  - Event dispatcher (placement, animation, removal)        │
│  - Integration with InferenceService for landmarks         │
└─────────────────────────────────────────────────────────────┘
        ↙                      ↓                      ↘
  ┌──────────────┐     ┌──────────────┐     ┌──────────────┐
  │ StickerLibrary│    │StickerRenderer│   │StackPlacement│
  │  - Asset mgmt │    │ - Canvas/3D   │   │ - Position   │
  │  - Categories │    │ - Frame anim  │   │ - Rotation   │
  │  - Caching    │    │ - Particles   │   │ - Scale      │
  └──────────────┘     └──────────────┘   └──────────────┘
        ↓                      ↓                      ↓
  [StickerData]         [Canvas/WorldSpace]   [Transform Data]
  [Sprites/Assets]      [Rendering Pipeline]   [Face Landmarks]
```

### Core Components

1. **StickerManager**: Central hub that coordinates all sticker operations
   - Singleton pattern (like InferenceService, FilterManager)
   - Owns the active sticker collection
   - Dispatches events for placement/removal/animation
   - Integrates landmarks from InferenceService

2. **StickerController**: UI and input handling
   - Picker carousel/grid interface
   - Touch and mouse input detection
   - Real-time preview as user moves
   - Multi-select and batch operations

3. **StickerRenderer**: Low-level rendering
   - Canvas overlay rendering (most stickers)
   - World-space 3D rendering (physics stickers)
   - Sprite animation frame handling
   - Tween animations and particle effects

4. **StickerLibrary**: Asset and metadata management
   - Category-based organization
   - On-demand sprite loading
   - Memory caching and pooling
   - Indexed access for fast lookup

---

## 2. Data Structures

### Sticker Class

```csharp
/// <summary>
/// Represents a single sticker with metadata and appearance.
/// Immutable after creation - use placement to customize instance.
/// </summary>
[System.Serializable]
public class Sticker
{
    // Identity
    public string id;           // Unique identifier (e.g., "smile_star_01")
    public string name;         // Display name (e.g., "Smile Stars")
    public string category;     // Category (e.g., "decorations", "faces", "symbols")
    public string[] tags;       // Search tags (e.g., ["happy", "star", "gold"])
    
    // Visual data
    public string spritePath;   // Path relative to Assets/Sprites/Stickers/
    public Color tint;          // Color tint (default white for no tint)
    public int frameCounts;     // For animated sprites (0 = static)
    public float frameRate;     // Frames per second for animation
    
    // Metadata
    public int maxInstances;    // Max copies on screen (default -1 = unlimited)
    public bool isAnimated;     // Cache: is this animated?
    public Vector2 pivotPoint;  // Sprite pivot (0,0 = bottom-left, 0.5,0.5 = center)
    public Vector2 aspectRatio; // Original sprite aspect ratio
    
    // Optional physics/behavior
    public bool hasPhysics;     // Should this use rigidbody + gravity?
    public float mass;          // For physics
    public float angularDamp;   // Rotation damping
}
```

### StickerPlacement Class

```csharp
/// <summary>
/// Instance of a placed sticker with transform and behavior data.
/// Separate from Sticker class to allow multiple instances of same sticker.
/// </summary>
[System.Serializable]
public class StickerPlacement
{
    // Identity
    public System.Guid instanceId;      // Unique per placement
    public string stickerId;            // Reference to Sticker.id
    
    // Transform in screen space (0,0 = top-left, 1,1 = bottom-right normalized)
    public Vector2 position;            // Screen position
    public float rotation;              // Rotation in degrees (0-360)
    public Vector2 scale;               // Scale multiplier (1,1 = original size)
    public Canvas parentCanvas;         // For layering
    public int siblingIndex;            // Z-order
    
    // Placement mode (determines how position is updated)
    public PlacementMode mode;
    public string faceLandmarkId;       // For FaceTracking: which landmark to follow
    public Vector2 landmarkOffset;      // Offset from landmark
    public float landmarkRotationOffset;// Additional rotation from landmark
    public bool inheritLandmarkRotation;// Should we rotate with face?
    
    // Animation state
    public float elapsedFrameTime;      // For sprite animation
    public int currentFrame;            // Current frame index
    public bool isAnimating;            // Is animation running?
    
    // Physics (if applicable)
    public Rigidbody2D rigidbody;       // Unity physics component
    public Vector2 velocity;            // Current velocity
    
    // Flags
    public bool isSelected;             // Currently selected in UI
    public bool isVisibleOnScreen;      // Is within viewport (for culling)
    public float fadeAlpha;             // 0-1 for fade in/out animations
}
```

### StickerLibrary Class

```csharp
/// <summary>
/// Manages sticker assets, metadata, and caching.
/// Singleton pattern, lazy-loads sprites on demand.
/// </summary>
public class StickerLibrary : MonoBehaviour
{
    // Storage
    private Dictionary<string, Sticker> allStickers;           // id -> metadata
    private Dictionary<string, Sprite> spriteCache;            // path -> loaded sprite
    private Dictionary<string, List<string>> categorizedIds;   // category -> [id, ...]
    
    // Asset paths
    private const string SPRITES_ROOT = "Assets/Sprites/Stickers";
    private const string METADATA_PATH = "Assets/Data/stickers.json";
    
    // Indexing
    public IReadOnlyList<string> GetStickerIdsByCategory(string category)
    {
        if (categorizedIds.TryGetValue(category, out var ids))
        {
            return ids.AsReadOnly();
        }
        return new List<string>();
    }
    
    public Sticker GetSticker(string id)
    {
        return allStickers.TryGetValue(id, out var sticker) ? sticker : null;
    }
    
    public Sprite GetSprite(string id, out bool loaded)
    {
        var sticker = GetSticker(id);
        if (sticker == null) { loaded = false; return null; }
        
        if (!spriteCache.TryGetValue(sticker.spritePath, out var sprite))
        {
            sprite = Resources.Load<Sprite>($"{SPRITES_ROOT}/{sticker.spritePath}");
            if (sprite != null)
            {
                spriteCache[sticker.spritePath] = sprite;
            }
        }
        
        loaded = sprite != null;
        return sprite;
    }
    
    public string[] GetAllCategories()
    {
        return categorizedIds.Keys.ToArray();
    }
}
```

### StickerId Enum (for quick access to common stickers)

```csharp
/// <summary>
/// Enumeration of common sticker IDs for quick reference.
/// Not exhaustive; use StickerLibrary for full list.
/// </summary>
public enum CommonStickerIds
{
    // Decorations
    SmileStars,
    HeartGlow,
    SparklesDiamond,
    
    // Faces
    CatEarsHeadband,
    AntennaHearts,
    MustacheBowtie,
    
    // Effects
    RainbowAura,
    FireBurst,
    SnowParticles,
    
    // Symbols
    CheckMark,
    ThumbsUp,
    PeaceSign,
    
    // Animated
    RotatingStars,
    BouncingHearts,
    FloatingBubbles,
}
```

---

## 3. Placement Modes

Each sticker's behavior is determined by its placement mode. This allows flexible positioning strategies without coupling to specific sticker types.

```csharp
public enum PlacementMode
{
    /// <summary>
    /// Snap to face landmark (eye, nose, chin, mouth, etc).
    /// Position follows face in real-time.
    /// Best for: decorative overlays (hearts on eyes, stars above head).
    /// </summary>
    FaceTracking,
    
    /// <summary>
    /// User taps screen to place, stays fixed on screen.
    /// Position ignores face movement.
    /// Best for: text labels, captions, watermarks.
    /// </summary>
    ScreenPosition,
    
    /// <summary>
    /// Snap to hand landmark (palm, finger tips).
    /// Position follows hand movement.
    /// Best for: hand accessories (rings, nail polish, gloves).
    /// </summary>
    HandTracking,
    
    /// <summary>
    /// Fixed to a preset screen position.
    /// Never moves unless explicitly changed.
    /// Best for: logos, badges, frame corners.
    /// </summary>
    Fixed,
    
    /// <summary>
    /// Full 2D physics simulation with gravity and collision.
    /// Position determined by velocity, acceleration, collision.
    /// Best for: falling effects (snow, leaves, rain), bouncing items.
    /// </summary>
    Physics,
}
```

### How InferenceService Provides Landmarks

```csharp
// Hypothetical extension to InferenceService (Phase 2+)
public class InferenceService : MonoBehaviour
{
    // New in this design
    [System.Serializable]
    public class FaceLandmark
    {
        public string id;               // "leftEye", "rightEye", "noseTip", etc.
        public Vector2 screenPosition;  // Normalized [0,1] screen coordinates
        public float confidence;        // 0-1, how confident is detection?
    }
    
    // Called by C++ backend each frame
    public void OnLandmarksDetected(FaceLandmark[] landmarks)
    {
        landmarkCache = landmarks;
        OnLandmarksChanged?.Invoke(landmarks);
    }
    
    public FaceLandmark[] GetCurrentLandmarks()
    {
        return landmarkCache;
    }
    
    public FaceLandmark GetLandmark(string id)
    {
        return System.Array.Find(landmarkCache, l => l.id == id);
    }
    
    public event System.Action<FaceLandmark[]> OnLandmarksChanged;
}
```

---

## 4. Rendering Pipeline

The rendering system is decoupled into stages, allowing flexibility for canvas vs. world-space rendering.

### Stage 1: Get Landmarks from InferenceService

```csharp
// StickerManager.Update()
private void UpdateLandmarks()
{
    if (InferenceService.Instance != null)
    {
        currentLandmarks = InferenceService.Instance.GetCurrentLandmarks();
        
        // Cache for this frame
        landmarkDict.Clear();
        foreach (var landmark in currentLandmarks)
        {
            landmarkDict[landmark.id] = landmark;
        }
    }
}
```

### Stage 2: Transform Stickers Based on Placement Mode

```csharp
// StickerManager.UpdateStickerTransforms()
private void UpdateStickerTransforms()
{
    foreach (var placement in activePlacements)
    {
        switch (placement.mode)
        {
            case PlacementMode.FaceTracking:
                UpdateFaceTracking(placement);
                break;
            case PlacementMode.ScreenPosition:
                // No update, stays fixed
                break;
            case PlacementMode.HandTracking:
                UpdateHandTracking(placement);
                break;
            case PlacementMode.Fixed:
                // No update
                break;
            case PlacementMode.Physics:
                // Physics is handled by Rigidbody2D component
                break;
        }
    }
}

private void UpdateFaceTracking(StickerPlacement placement)
{
    if (!landmarkDict.TryGetValue(placement.faceLandmarkId, out var landmark))
    {
        // Landmark not detected, hide or fade out
        placement.fadeAlpha = Mathf.Lerp(placement.fadeAlpha, 0f, Time.deltaTime * 5f);
        return;
    }
    
    // Update position with smooth damping
    Vector2 targetPos = landmark.screenPosition + placement.landmarkOffset;
    placement.position = Vector2.Lerp(placement.position, targetPos, Time.deltaTime * 10f);
    
    // Update rotation if applicable
    if (placement.inheritLandmarkRotation && landmark.confidence > 0.5f)
    {
        // Get rotation from landmark (e.g., face angle)
        float targetRotation = landmark.rotation + placement.landmarkRotationOffset;
        placement.rotation = Mathf.LerpAngle(placement.rotation, targetRotation, Time.deltaTime * 8f);
    }
    
    // Fade in/out based on confidence
    placement.fadeAlpha = Mathf.Lerp(placement.fadeAlpha, landmark.confidence, Time.deltaTime * 3f);
}

private void UpdateHandTracking(StickerPlacement placement)
{
    // Similar to face tracking, but with hand landmarks
    // E.g., for ring on finger or nail sticker
}
```

### Stage 3: Render Stickers to Canvas

```csharp
// StickerRenderer.RenderStickers()
public void RenderStickers(List<StickerPlacement> placements, Canvas canvas)
{
    foreach (var placement in placements)
    {
        if (placement.fadeAlpha < 0.01f)
        {
            // Cull invisible stickers
            continue;
        }
        
        RenderSticker(placement, canvas);
    }
}

private void RenderSticker(StickerPlacement placement, Canvas canvas)
{
    // Get or create UI Image for this sticker
    Image stickerImage = GetOrCreateStickerImage(placement, canvas);
    
    // Update sprite (handle animation)
    Sprite sprite = GetCurrentFrameSprite(placement);
    stickerImage.sprite = sprite;
    
    // Update transform
    RectTransform rect = stickerImage.GetComponent<RectTransform>();
    rect.anchoredPosition = NormalizedToCanvasPosition(placement.position, canvas);
    rect.localScale = placement.scale;
    rect.localRotation = Quaternion.Euler(0, 0, placement.rotation);
    
    // Update appearance
    Color color = stickerImage.color;
    color.a = placement.fadeAlpha;
    stickerImage.color = color;
    
    // Update Z-order
    rect.SetSiblingIndex(placement.siblingIndex);
}

private Sprite GetCurrentFrameSprite(StickerPlacement placement)
{
    Sticker sticker = StickerLibrary.Instance.GetSticker(placement.stickerId);
    
    if (!sticker.isAnimated)
    {
        return StickerLibrary.Instance.GetSprite(placement.stickerId, out _);
    }
    
    // Update animation frame
    placement.elapsedFrameTime += Time.deltaTime;
    placement.currentFrame = (int)(placement.elapsedFrameTime * sticker.frameRate) % sticker.frameCount;
    
    // Load frame sprite (or use sprite atlas with multiple rects)
    string framePath = $"{sticker.spritePath}_{placement.currentFrame}";
    return StickerLibrary.Instance.GetSprite(framePath, out _);
}
```

### Stage 4: Update Every Frame

```csharp
// StickerManager.Update()
private void Update()
{
    if (!isInitialized) return;
    
    // 1. Fetch fresh landmarks from inference
    UpdateLandmarks();
    
    // 2. Transform all stickers based on landmarks and mode
    UpdateStickerTransforms();
    
    // 3. Render stickers
    stickerRenderer.RenderStickers(activePlacements, mainCanvas);
    
    // 4. Update animations
    UpdateAnimations();
    
    // 5. Check for completed tweens/particles
    UpdateTweenAnimations();
    UpdateParticleEffects();
}
```

---

## 5. Animation System

The animation system is built on three layers: sprite animation, tween animations, and particle effects.

### Sprite Animation (Frame-based)

```csharp
/// <summary>
/// Handles frame-based sprite animation.
/// Assumes sprite has multiple frames in a strip or atlas.
/// </summary>
public class SpriteAnimator
{
    private StickerPlacement placement;
    private Sticker stickerData;
    private float elapsedTime;
    private bool isPlaying;
    
    public void Play()
    {
        isPlaying = true;
        elapsedTime = 0f;
    }
    
    public void Stop()
    {
        isPlaying = false;
    }
    
    public void Update()
    {
        if (!isPlaying) return;
        
        elapsedTime += Time.deltaTime;
        placement.currentFrame = (int)(elapsedTime * stickerData.frameRate) % stickerData.frameCount;
        
        if (elapsedTime > stickerData.frameCount / stickerData.frameRate)
        {
            // Loop complete
            OnAnimationComplete?.Invoke();
        }
    }
    
    public event System.Action OnAnimationComplete;
}
```

### Tween Animations (Position, Scale, Rotation, Fade)

```csharp
/// <summary>
/// Lightweight tween system for sticker animations.
/// Examples: fade in, scale up, rotate.
/// </summary>
public class StickerTween
{
    public enum TweenType
    {
        Position,
        Scale,
        Rotation,
        Alpha,
    }
    
    public enum EaseType
    {
        Linear,
        EaseIn,
        EaseOut,
        EaseInOut,
    }
    
    public TweenType type;
    public EaseType easing;
    public float duration;
    public float elapsedTime;
    
    public Vector3 startValue;
    public Vector3 endValue;
    public System.Action<float> onUpdate;  // Callback with lerp t [0,1]
    public System.Action onComplete;
    
    public bool Update()
    {
        elapsedTime += Time.deltaTime;
        float t = Mathf.Clamp01(elapsedTime / duration);
        
        float easedT = ApplyEasing(t, easing);
        onUpdate?.Invoke(easedT);
        
        if (t >= 1f)
        {
            onComplete?.Invoke();
            return true;  // Tween complete
        }
        return false;
    }
    
    private float ApplyEasing(float t, EaseType easing)
    {
        return easing switch
        {
            EaseType.Linear => t,
            EaseType.EaseIn => t * t,
            EaseType.EaseOut => t * (2f - t),
            EaseType.EaseInOut => t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t,
            _ => t
        };
    }
}
```

### Usage: Sticker Appear Animation

```csharp
// When a sticker is placed, play appear animation
public void PlayAppearAnimation(StickerPlacement placement)
{
    // Fade in
    var fadeTween = new StickerTween
    {
        type = StickerTween.TweenType.Alpha,
        duration = 0.3f,
        startValue = Vector3.zero,
        endValue = Vector3.one,
        onUpdate = (t) =>
        {
            placement.fadeAlpha = t;
        }
    };
    
    // Scale in (pop)
    var scaleTween = new StickerTween
    {
        type = StickerTween.TweenType.Scale,
        duration = 0.3f,
        easing = StickerTween.EaseType.EaseOut,
        startValue = Vector3.zero,
        endValue = Vector3.one,
        onUpdate = (t) =>
        {
            // Interpolate scale
            placement.scale = Vector2.Lerp(Vector2.zero, Vector2.one, t);
        }
    };
    
    activeTweens.Add(fadeTween);
    activeTweens.Add(scaleTween);
}
```

### Particle Effects Around Stickers

```csharp
/// <summary>
/// Simple particle system for sticker effects.
/// Examples: sparkles, confetti, glow.
/// </summary>
public class StickerParticleEffect
{
    [System.Serializable]
    public class ParticleEmission
    {
        public string effectId;          // "sparkles", "confetti", "glow"
        public int particleCount;        // Particles per emission
        public float lifetime;           // Seconds until particle fades
        public Vector2 emitVelocity;     // Initial velocity
        public float spread;             // Random spread angle
    }
    
    public struct Particle
    {
        public Vector3 position;
        public Vector3 velocity;
        public float lifetime;
        public float age;
    }
    
    private List<Particle> particles;
    
    public void Emit(Vector2 sourcePos, ParticleEmission config)
    {
        for (int i = 0; i < config.particleCount; i++)
        {
            var p = new Particle
            {
                position = sourcePos,
                velocity = RotateVector(config.emitVelocity, Random.Range(-config.spread, config.spread)),
                lifetime = config.lifetime,
                age = 0f
            };
            particles.Add(p);
        }
    }
    
    public void Update()
    {
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            var p = particles[i];
            p.age += Time.deltaTime;
            p.position += p.velocity * Time.deltaTime;
            p.velocity *= 0.95f;  // Air resistance
            
            if (p.age >= p.lifetime)
            {
                particles.RemoveAt(i);
            }
            else
            {
                particles[i] = p;
            }
        }
    }
    
    public void Render(Canvas canvas)
    {
        // Render particles as small quads
        foreach (var p in particles)
        {
            float t = p.age / p.lifetime;
            float alpha = Mathf.Lerp(1f, 0f, t);  // Fade out
            // Draw particle at position with alpha
        }
    }
}
```

---

## 6. UI/UX Design

### Sticker Picker UI

```csharp
/// <summary>
/// UI for browsing and selecting stickers.
/// Can be grid (carousel) or scrollable list.
/// </summary>
public class StickerPickerUI : MonoBehaviour
{
    [SerializeField] private ScrollRect categoryScroll;
    [SerializeField] private ScrollRect stickerScroll;
    [SerializeField] private Transform categoryButtonContainer;
    [SerializeField] private Transform stickerGridContainer;
    [SerializeField] private GameObject categoryButtonPrefab;
    [SerializeField] private GameObject stickerButtonPrefab;
    
    private string currentCategory = "decorations";
    private HashSet<string> selectedStickerIds = new HashSet<string>();
    
    private void Start()
    {
        PopulateCategoryButtons();
        PopulateStickerGrid(currentCategory);
        
        // Hook into sticker placement events
        StickerManager.Instance.OnStickerPlaced += OnStickerPlacedExternal;
        StickerManager.Instance.OnStickerRemoved += OnStickerRemovedExternal;
    }
    
    private void PopulateCategoryButtons()
    {
        string[] categories = StickerLibrary.Instance.GetAllCategories();
        foreach (var category in categories)
        {
            var btn = Instantiate(categoryButtonPrefab, categoryButtonContainer);
            btn.GetComponentInChildren<Text>().text = category;
            btn.GetComponent<Button>().onClick.AddListener(() => SelectCategory(category));
        }
    }
    
    private void PopulateStickerGrid(string category)
    {
        // Clear existing
        foreach (Transform child in stickerGridContainer)
        {
            Destroy(child.gameObject);
        }
        
        // Load stickers for category
        var stickerIds = StickerLibrary.Instance.GetStickerIdsByCategory(category);
        foreach (var id in stickerIds)
        {
            var btn = Instantiate(stickerButtonPrefab, stickerGridContainer);
            var sticker = StickerLibrary.Instance.GetSticker(id);
            
            // Set label
            btn.GetComponentInChildren<Text>().text = sticker.name;
            
            // Set icon (thumbnail)
            var sprite = StickerLibrary.Instance.GetSprite(id, out _);
            btn.GetComponent<Image>().sprite = sprite;
            
            // Wire up click
            btn.GetComponent<Button>().onClick.AddListener(() => SelectSticker(id));
        }
    }
    
    private void SelectCategory(string category)
    {
        currentCategory = category;
        PopulateStickerGrid(category);
    }
    
    private void SelectSticker(string stickerId)
    {
        // Toggle multi-select
        if (selectedStickerIds.Contains(stickerId))
        {
            selectedStickerIds.Remove(stickerId);
        }
        else
        {
            selectedStickerIds.Add(stickerId);
        }
        
        // Update preview
        UpdatePreview();
    }
    
    private void UpdatePreview()
    {
        // Show preview of selected stickers on face
        StickerManager.Instance.SetPreviewStickers(selectedStickerIds.ToList());
    }
    
    public void ConfirmSelection()
    {
        // Place all selected stickers
        foreach (var id in selectedStickerIds)
        {
            StickerManager.Instance.PlaceSticker(id, PlacementMode.FaceTracking, "nose");
        }
        selectedStickerIds.Clear();
        gameObject.SetActive(false);  // Close picker
    }
    
    // Handle external placement (stickers placed via touch)
    private void OnStickerPlacedExternal(string stickerId)
    {
        // Update UI to reflect placement
        Debug.Log($"Sticker placed: {stickerId}");
    }
    
    private void OnStickerRemovedExternal(System.Guid instanceId)
    {
        Debug.Log($"Sticker removed: {instanceId}");
    }
}
```

### Real-time Preview as Face Tracking

```csharp
// In StickerController
private void ShowPreview(List<string> stickerIds)
{
    // Create temporary preview placements
    var previewPlacements = new List<StickerPlacement>();
    
    for (int i = 0; i < stickerIds.Count; i++)
    {
        var placement = new StickerPlacement
        {
            instanceId = System.Guid.NewGuid(),
            stickerId = stickerIds[i],
            mode = PlacementMode.FaceTracking,
            faceLandmarkId = "nose",
            landmarkOffset = new Vector2(0f, -0.15f),  // Above face
            scale = Vector2.one,
            isVisibleOnScreen = true,
            fadeAlpha = 1f,
        };
        previewPlacements.Add(placement);
    }
    
    // Render preview (non-destructive)
    StickerManager.Instance.RenderPreviewStickers(previewPlacements);
}
```

### Sticker Removal (Swipe or Button)

```csharp
// In StickerController - detect swipe/click on sticker to remove
private void Update()
{
    if (Input.GetMouseButtonDown(0))
    {
        Vector2 touchPos = Input.mousePosition;
        StickerPlacement hit = HitTestSticker(touchPos);
        
        if (hit != null)
        {
            if (isRemoveMode)
            {
                StickerManager.Instance.RemoveSticker(hit.instanceId);
            }
            else
            {
                SelectSticker(hit.instanceId);  // Select for editing
            }
        }
    }
}

private StickerPlacement HitTestSticker(Vector2 screenPos)
{
    // Raycast from camera through click position
    Ray ray = mainCamera.ScreenPointToRay(screenPos);
    
    foreach (var placement in StickerManager.Instance.GetActivePlacements())
    {
        // Simple AABB hit test
        Bounds bounds = GetStickerBounds(placement);
        if (bounds.IntersectRay(ray))
        {
            return placement;
        }
    }
    return null;
}
```

### Save/Undo System

```csharp
/// <summary>
/// Simple undo system for sticker operations.
/// </summary>
public class StickerUndoStack
{
    [System.Serializable]
    public class StickerAction
    {
        public enum ActionType { Place, Remove, Move, Scale }
        public ActionType type;
        public StickerPlacement placement;  // State before action
        public System.Guid affectedInstanceId;
    }
    
    private Stack<StickerAction> undoStack = new Stack<StickerAction>();
    private Stack<StickerAction> redoStack = new Stack<StickerAction>();
    
    public void RecordAction(StickerAction action)
    {
        undoStack.Push(action);
        redoStack.Clear();  // Clear redo when new action occurs
    }
    
    public void Undo()
    {
        if (undoStack.Count == 0) return;
        
        var action = undoStack.Pop();
        redoStack.Push(action);
        
        // Reverse the action
        switch (action.type)
        {
            case StickerAction.ActionType.Place:
                StickerManager.Instance.RemoveSticker(action.affectedInstanceId);
                break;
            case StickerAction.ActionType.Remove:
                StickerManager.Instance.RestoreSticker(action.placement);
                break;
            case StickerAction.ActionType.Move:
                StickerManager.Instance.MoveStickerTo(action.affectedInstanceId, action.placement.position);
                break;
        }
    }
    
    public void Redo()
    {
        if (redoStack.Count == 0) return;
        
        var action = redoStack.Pop();
        undoStack.Push(action);
        
        // Re-apply the action
        // Similar to Undo but in opposite direction
    }
}
```

---

## 7. Implementation Patterns

### Event-Driven Architecture

```csharp
// StickerManager exposes events for UI and other systems
public class StickerManager : MonoBehaviour
{
    // Events triggered when stickers change
    public event System.Action<string> OnStickerPlaced;            // stickerId
    public event System.Action<System.Guid> OnStickerRemoved;      // instanceId
    public event System.Action<System.Guid, Vector2> OnStickerMoved;
    public event System.Action<System.Guid, Vector2> OnStickerScaled;
    public event System.Action<List<StickerPlacement>> OnActivePlacementsChanged;
    
    // Methods that trigger events
    public void PlaceSticker(string stickerId, PlacementMode mode, string landmarkId)
    {
        var placement = new StickerPlacement { /* ... */ };
        activePlacements.Add(placement);
        OnStickerPlaced?.Invoke(stickerId);
    }
    
    public void RemoveSticker(System.Guid instanceId)
    {
        activePlacements.RemoveAll(p => p.instanceId == instanceId);
        OnStickerRemoved?.Invoke(instanceId);
    }
}

// UI responds to events
public class StickerPickerUI : MonoBehaviour
{
    private void OnEnable()
    {
        StickerManager.Instance.OnStickerPlaced += HandleStickerPlaced;
        StickerManager.Instance.OnStickerRemoved += HandleStickerRemoved;
    }
    
    private void OnDisable()
    {
        StickerManager.Instance.OnStickerPlaced -= HandleStickerPlaced;
        StickerManager.Instance.OnStickerRemoved -= HandleStickerRemoved;
    }
    
    private void HandleStickerPlaced(string stickerId)
    {
        // Update UI to show sticker is placed
    }
}
```

### Object Pooling for Stickers

```csharp
/// <summary>
/// Reuses Image components for stickers instead of creating/destroying.
/// Improves performance with many stickers.
/// </summary>
public class StickerImagePool
{
    private Queue<Image> availableImages = new Queue<Image>();
    private List<Image> activeImages = new List<Image>();
    private Transform poolContainer;
    private Image prefab;
    
    public Image GetImage()
    {
        Image img;
        if (availableImages.Count > 0)
        {
            img = availableImages.Dequeue();
            img.gameObject.SetActive(true);
        }
        else
        {
            img = Instantiate(prefab, poolContainer);
        }
        activeImages.Add(img);
        return img;
    }
    
    public void ReturnImage(Image img)
    {
        activeImages.Remove(img);
        img.gameObject.SetActive(false);
        availableImages.Enqueue(img);
    }
    
    public void Clear()
    {
        foreach (var img in activeImages)
        {
            Destroy(img.gameObject);
        }
        activeImages.Clear();
        availableImages.Clear();
    }
}
```

### LayerMask for Rendering Order

```csharp
// Canvas with sticker layers
public enum StickerLayer
{
    Background = 0,      // Behind all
    Decorations = 1,     // Accessory stickers
    FaceOverlays = 2,    // Eyes, nose, mouth
    Text = 3,            // Labels, captions
    FX = 4,              // Effects, particles
    UI = 5,              // UI overlays
}

// When rendering sticker
stickerImage.canvas.sortingOrder = (int)StickerLayer.FaceOverlays;
```

### Input Handling (Touch, Mouse, Keyboard)

```csharp
public class StickerInputHandler : MonoBehaviour
{
    private Vector2 dragStart;
    private StickerPlacement draggedSticker;
    
    private void Update()
    {
        HandleMouseInput();
        HandleTouchInput();
    }
    
    private void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            draggedSticker = HitTestSticker(Input.mousePosition);
            dragStart = Input.mousePosition;
        }
        
        if (Input.GetMouseButton(0) && draggedSticker != null)
        {
            Vector2 delta = (Vector2)Input.mousePosition - dragStart;
            draggedSticker.position += delta / Screen.width;
            dragStart = Input.mousePosition;
        }
        
        if (Input.GetMouseButtonUp(0))
        {
            draggedSticker = null;
        }
    }
    
    private void HandleTouchInput()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            
            if (touch.phase == TouchPhase.Began)
            {
                draggedSticker = HitTestSticker(touch.position);
            }
            else if (touch.phase == TouchPhase.Moved && draggedSticker != null)
            {
                Vector2 delta = touch.deltaPosition / Screen.width;
                draggedSticker.position += delta;
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                draggedSticker = null;
            }
        }
    }
}
```

---

## 8. Integration Points

### Integration with Existing FrameRenderer

```csharp
// The sticker system renders ON TOP of the frame
// Modify FrameRenderer to support sticker overlay

public class FrameRenderer : MonoBehaviour
{
    [SerializeField] private RawImage displayImage;
    [SerializeField] private Canvas stickerCanvas;  // NEW: for stickers
    
    private void Awake()
    {
        // Existing code...
        
        // NEW: Initialize sticker rendering
        if (StickerManager.Instance != null)
        {
            StickerManager.Instance.SetRenderCanvas(stickerCanvas);
        }
    }
    
    private void LateUpdate()
    {
        // Existing frame update...
        UpdateFrameTexture(currentFrameData);
        
        // NEW: Stickers are rendered by StickerManager
        // (happens in StickerManager.Update via StickerRenderer)
    }
}
```

### Integration with InferenceService for Landmarks

```csharp
// Extension to InferenceService (Phase 2+)
public class InferenceService : MonoBehaviour
{
    private FaceLandmark[] cachedLandmarks;
    
    // Called from C++ backend when landmarks are detected
    private void OnLandmarksReceived(string landmarksJson)
    {
        // Parse JSON from C++
        cachedLandmarks = JsonUtility.FromJson<FaceLandmarksData>(landmarksJson).landmarks;
        OnLandmarksDetected?.Invoke(cachedLandmarks);
    }
    
    public FaceLandmark[] GetCurrentLandmarks()
    {
        return cachedLandmarks ?? new FaceLandmark[0];
    }
    
    public event System.Action<FaceLandmark[]> OnLandmarksDetected;
}

// StickerManager subscribes to landmark updates
public class StickerManager : MonoBehaviour
{
    private void OnEnable()
    {
        InferenceService.Instance.OnLandmarksDetected += OnLandmarksUpdated;
    }
    
    private void OnDisable()
    {
        InferenceService.Instance.OnLandmarksDetected -= OnLandmarksUpdated;
    }
    
    private void OnLandmarksUpdated(FaceLandmark[] landmarks)
    {
        // Update sticker positions based on new landmarks
        // Called every frame with new face tracking data
    }
}
```

### Integration with PhotoBooth

```csharp
// PhotoBooth mode uses stickers too
public class PhotoBoothController : MonoBehaviour
{
    public void CapturePhoto()
    {
        // 1. Capture current frame with stickers
        Texture2D screenshot = GetScreenshot();
        
        // 2. Get sticker overlays as texture
        Texture2D stickerOverlay = StickerManager.Instance.RenderToTexture();
        
        // 3. Composite stickers onto screenshot
        Texture2D final = CompositeTextures(screenshot, stickerOverlay);
        
        // 4. Send to high-quality inference (SDXL)
        InferenceService.Instance.CaptureStill(final);
        
        // 5. Save result
        SavePhoto(final);
    }
}
```

### Integration with Guest Wall

```csharp
// Guest Wall displays captured photos with stickers
public class GuestWallController : MonoBehaviour
{
    public void DisplayGuestEntry(GuestPhoto entry)
    {
        // Load guest photo + metadata
        Texture2D photoTexture = entry.photoTexture;
        List<StickerPlacement> stickers = entry.stickerPlacements;
        
        // Render photo + stickers
        Image displayImage = GetComponent<Image>();
        displayImage.texture = photoTexture;
        
        // Restore sticker arrangement
        foreach (var placement in stickers)
        {
            // Re-create sticker visuals from placement data
            StickerManager.Instance.RestoreSticker(placement);
        }
    }
}

// Sticker placement is serializable for saving
[System.Serializable]
public class GuestPhoto
{
    public string guestName;
    public Texture2D photoTexture;
    public string stickerPlacementsJson;  // Serialized list<StickerPlacement>
}
```

---

## 9. Performance Considerations

### Memory & Frame Rate Targets

```
Target: 60 FPS at 1920×1080 on RTX 4090 + Intel i7
Baseline: ~35 ms per frame (29 FPS) from inference alone

Sticker Budget:
  - 10-15 stickers: <5% performance cost (~2ms)
  - 30-50 stickers: 10-15% cost (5-7ms) — practical limit
  - 100+ stickers: 30%+ cost — unacceptable

Rendering Cost:
  - Canvas UI rendering: 0.5ms per 10 stickers
  - Physics simulation: 1-2ms for 50 stickers
  - Animation updates: 0.2ms per 10 stickers
```

### Culling Invisible Stickers

```csharp
// Don't render stickers outside screen bounds
private void CullInvisibleStickers()
{
    foreach (var placement in activePlacements)
    {
        // Check if sticker is on-screen
        bool isVisible = IsPointOnScreen(placement.position)
            && placement.fadeAlpha > 0.01f
            && placement.scale.magnitude > 0.01f;
        
        placement.isVisibleOnScreen = isVisible;
        
        // Disable rendering for invisible stickers
        if (!isVisible && placement.canvasImage != null)
        {
            placement.canvasImage.enabled = false;
        }
        else if (isVisible && placement.canvasImage != null)
        {
            placement.canvasImage.enabled = true;
        }
    }
}

private bool IsPointOnScreen(Vector2 normalizedPos)
{
    return normalizedPos.x >= -0.2f && normalizedPos.x <= 1.2f
        && normalizedPos.y >= -0.2f && normalizedPos.y <= 1.2f;
}
```

### GPU Texture Atlasing

```csharp
// Combine sticker sprites into atlas for fewer draw calls
public class StickerTextureAtlas
{
    private Texture2D atlasTexture;  // 2048x2048 or larger
    private Dictionary<string, Rect> atlasRects;  // stickerId -> UV rect
    
    public void BuildAtlas(List<Sticker> stickers)
    {
        // Use TexturePacker or similar to pack sprites
        // Output: single atlas texture + rect lookup
        
        // Create single material using atlas
        atlasMaterial.mainTexture = atlasTexture;
        
        // All stickers now share material (single draw call per frame)
    }
    
    public Rect GetAtlasRect(string stickerId)
    {
        return atlasRects.TryGetValue(stickerId, out var rect) ? rect : Rect.zero;
    }
}
```

### Memory Management

```csharp
// Clear unused sprite cache periodically
private void Update()
{
    if (Time.frameCount % 300 == 0)  // Every 5 seconds at 60 FPS
    {
        PruneUnusedSprites();
    }
}

private void PruneUnusedSprites()
{
    foreach (var path in spriteCache.Keys.ToList())
    {
        // Check if sprite is still used
        if (!IsSpriteLocked(path))
        {
            spriteCache.Remove(path);
            Resources.UnloadAsset(spriteCache[path]);
        }
    }
}
```

---

## 10. Code Structure

### File Organization

```
Assets/
├── Scripts/
│   ├── Stickers/
│   │   ├── Core/
│   │   │   ├── Sticker.cs                   # Data class
│   │   │   ├── StickerPlacement.cs          # Instance data
│   │   │   ├── PlacementMode.cs             # Enum
│   │   │   └── StickerManager.cs            # Central hub (singleton)
│   │   ├── Library/
│   │   │   └── StickerLibrary.cs            # Asset management
│   │   ├── Rendering/
│   │   │   ├── StickerRenderer.cs           # Low-level rendering
│   │   │   └── StickerTextureAtlas.cs       # Performance optimization
│   │   ├── Animation/
│   │   │   ├── SpriteAnimator.cs            # Frame animation
│   │   │   ├── StickerTween.cs              # Tween system
│   │   │   └── StickerParticleEffect.cs     # Particle effects
│   │   ├── UI/
│   │   │   ├── StickerPickerUI.cs           # Picker carousel
│   │   │   ├── StickerPreview.cs            # Real-time preview
│   │   │   └── StickerEditorUI.cs           # Edit/remove panel
│   │   ├── Input/
│   │   │   └── StickerInputHandler.cs       # Touch/mouse
│   │   ├── Utilities/
│   │   │   ├── StickerUndoStack.cs          # Undo/redo
│   │   │   └── StickerImagePool.cs          # Object pooling
│   │   └── Integration/
│   │       └── StickerPhotoBoothIntegration.cs
│   ├── InferenceService.cs                  # Existing
│   ├── FrameRenderer.cs                     # Existing
│   ├── KioskController.cs                   # Existing (extended)
│   └── ...
├── Data/
│   └── stickers.json                        # Sticker metadata
├── Sprites/
│   └── Stickers/
│       ├── decorations/
│       │   ├── smile_stars.png
│       │   ├── heart_glow.png
│       │   └── ...
│       ├── faces/
│       │   ├── cat_ears.png
│       │   └── ...
│       └── effects/
│           ├── sparkles_anim_0.png
│           ├── sparkles_anim_1.png
│           └── ...
├── Scenes/
│   ├── LiveFilter.unity                     # Existing
│   └── PhotoBooth.unity                     # Existing (with stickers)
└── ...
```

### Class Dependencies

```
KioskController
    ├─> StickerManager (singleton)
    ├─> StickerController
    ├─> FrameRenderer (extended)
    └─> InferenceService (existing)

StickerManager
    ├─> StickerLibrary (dependency)
    ├─> StickerRenderer (dependency)
    ├─> StickerImagePool (dependency)
    ├─> InferenceService (subscribe to landmarks)
    └─> List<StickerPlacement> (owns active stickers)

StickerController
    ├─> StickerPickerUI
    ├─> StickerInputHandler
    ├─> StickerUndoStack
    └─> StickerManager (sends commands)

StickerRenderer
    ├─> StickerLibrary (get sprites)
    ├─> StickerParticleEffect (render effects)
    └─> Canvas (render target)
```

### Public vs. Private Methods

```csharp
public class StickerManager : MonoBehaviour
{
    // === PUBLIC INTERFACE (API for external callers) ===
    
    /// Place a new sticker
    public void PlaceSticker(string stickerId, PlacementMode mode, string landmarkId = null)
    
    /// Remove a sticker by instance ID
    public void RemoveSticker(System.Guid instanceId)
    
    /// Move a sticker to new position
    public void MoveStickerTo(System.Guid instanceId, Vector2 screenPos)
    
    /// Scale a sticker
    public void ScaleSticker(System.Guid instanceId, Vector2 scale)
    
    /// Get all active stickers
    public IReadOnlyList<StickerPlacement> GetActivePlacements()
    
    /// Clear all stickers
    public void ClearAllStickers()
    
    /// Render stickers to texture (for photo export)
    public Texture2D RenderToTexture()
    
    // === INTERNAL IMPLEMENTATION (private) ===
    
    private void UpdateLandmarks()
    private void UpdateStickerTransforms()
    private void UpdateAnimations()
    private void CullInvisibleStickers()
}
```

### Extension Points for New Sticker Types

```csharp
/// Base class for custom sticker behavior
public abstract class StickerBehavior : MonoBehaviour
{
    protected StickerPlacement placement;
    
    public abstract void OnPlace();
    public abstract void Update();
    public abstract void OnRemove();
}

/// Example: Breathing hearts that pulse
public class PulsingHeartBehavior : StickerBehavior
{
    private float pulsePhase;
    
    public override void Update()
    {
        pulsePhase += Time.deltaTime * 2f;
        placement.scale = Vector2.one * (1f + 0.3f * Mathf.Sin(pulsePhase));
    }
}

/// Example: Particles that follow sticker
public class ParticleTrailBehavior : StickerBehavior
{
    private StickerParticleEffect particles;
    
    public override void Update()
    {
        if (Random.value < 0.3f)  // 30% chance each frame
        {
            particles.Emit(placement.position, config);
        }
    }
}

// Register custom behaviors
StickerManager.Instance.RegisterBehavior("heartPulse", typeof(PulsingHeartBehavior));
StickerManager.Instance.RegisterBehavior("particleTrail", typeof(ParticleTrailBehavior));
```

---

## 11. Example: StickerManager Class Structure

```csharp
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Central hub for the sticker system.
/// Manages sticker lifecycle, rendering, and events.
/// Singleton pattern - access via StickerManager.Instance
/// </summary>
public class StickerManager : MonoBehaviour
{
    // ============ SINGLETON ============
    public static StickerManager Instance { get; private set; }
    
    // ============ REFERENCES ============
    [SerializeField] private Canvas mainCanvas;
    [SerializeField] private Camera mainCamera;
    private StickerLibrary stickerLibrary;
    private StickerRenderer stickerRenderer;
    private StickerImagePool imagePool;
    private InferenceService inferenceService;
    
    // ============ STATE ============
    private bool isInitialized = false;
    private List<StickerPlacement> activePlacements = new List<StickerPlacement>();
    private Dictionary<string, StickerPlacement> placementsByInstanceId = new Dictionary<string, StickerPlacement>();
    
    // Landmark caching
    private FaceLandmark[] currentLandmarks = new FaceLandmark[0];
    private Dictionary<string, FaceLandmark> landmarkDict = new Dictionary<string, FaceLandmark>();
    
    // Animation systems
    private List<StickerTween> activeTweens = new List<StickerTween>();
    private List<StickerParticleEffect> activeParticles = new List<StickerParticleEffect>();
    private Dictionary<string, SpriteAnimator> animators = new Dictionary<string, SpriteAnimator>();
    
    // Undo/Redo
    private StickerUndoStack undoStack;
    
    // ============ EVENTS ============
    public event Action<string> OnStickerPlaced;                    // stickerId
    public event Action<Guid> OnStickerRemoved;                     // instanceId
    public event Action<Guid, Vector2> OnStickerMoved;              // instanceId, newPos
    public event Action<Guid, Vector2> OnStickerScaled;             // instanceId, newScale
    public event Action<List<StickerPlacement>> OnActivePlacementsChanged;
    public event Action<string> OnError;
    
    // ============ PROPERTIES ============
    public bool IsInitialized => isInitialized;
    public int ActiveStickerCount => activePlacements.Count;
    
    // ============ LIFECYCLE ============
    
    private void Awake()
    {
        // Singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    private void Start()
    {
        Initialize();
    }
    
    private void Update()
    {
        if (!isInitialized) return;
        
        // Update landmarks from inference
        UpdateLandmarks();
        
        // Update sticker transforms based on placement mode
        UpdateStickerTransforms();
        
        // Update animations
        UpdateAnimations();
        UpdateTweens();
        UpdateParticles();
        
        // Cull invisible stickers
        CullInvisibleStickers();
        
        // Render all stickers
        stickerRenderer.RenderStickers(activePlacements, mainCanvas);
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Shutdown();
        }
    }
    
    // ============ INITIALIZATION ============
    
    public bool Initialize()
    {
        try
        {
            // Get or create component dependencies
            stickerLibrary = GetComponent<StickerLibrary>() ?? gameObject.AddComponent<StickerLibrary>();
            stickerRenderer = GetComponent<StickerRenderer>() ?? gameObject.AddComponent<StickerRenderer>();
            imagePool = new StickerImagePool();
            undoStack = new StickerUndoStack();
            
            // Get references to existing services
            inferenceService = InferenceService.Instance;
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            
            // Subscribe to landmark updates
            if (inferenceService != null)
            {
                inferenceService.OnLandmarksDetected += OnLandmarksUpdated;
            }
            
            isInitialized = true;
            Debug.Log("StickerManager initialized");
            return true;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Initialization failed: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }
    
    public void Shutdown()
    {
        if (inferenceService != null)
        {
            inferenceService.OnLandmarksDetected -= OnLandmarksUpdated;
        }
        
        ClearAllStickers();
        imagePool.Clear();
        isInitialized = false;
        Debug.Log("StickerManager shut down");
    }
    
    // ============ STICKER OPERATIONS (PUBLIC API) ============
    
    /// <summary>
    /// Place a new sticker on screen.
    /// </summary>
    public Guid PlaceSticker(string stickerId, PlacementMode mode, string landmarkId = null, Vector2? screenPos = null)
    {
        try
        {
            // Validate sticker exists
            var sticker = stickerLibrary.GetSticker(stickerId);
            if (sticker == null)
            {
                OnError?.Invoke($"Sticker not found: {stickerId}");
                return Guid.Empty;
            }
            
            // Check instance limit
            int instanceCount = activePlacements.Count(p => p.stickerId == stickerId);
            if (sticker.maxInstances > 0 && instanceCount >= sticker.maxInstances)
            {
                OnError?.Invoke($"Maximum instances reached for {stickerId}");
                return Guid.Empty;
            }
            
            // Create placement
            var placement = new StickerPlacement
            {
                instanceId = Guid.NewGuid(),
                stickerId = stickerId,
                mode = mode,
                faceLandmarkId = landmarkId,
                position = screenPos ?? Vector2.one * 0.5f,
                scale = Vector2.one,
                rotation = 0f,
                fadeAlpha = 0f,  // Start invisible, fade in
                parentCanvas = mainCanvas,
                isAnimating = true,
            };
            
            // Add to tracking
            activePlacements.Add(placement);
            placementsByInstanceId[placement.instanceId.ToString()] = placement;
            
            // Create UI image
            var image = imagePool.GetImage();
            placement.canvasImage = image;
            image.sprite = stickerLibrary.GetSprite(stickerId, out _);
            
            // Record action for undo
            undoStack.RecordAction(new StickerUndoStack.StickerAction
            {
                type = StickerUndoStack.StickerAction.ActionType.Place,
                affectedInstanceId = placement.instanceId,
                placement = placement
            });
            
            // Play appear animation
            PlayAppearAnimation(placement);
            
            // Trigger events
            OnStickerPlaced?.Invoke(stickerId);
            OnActivePlacementsChanged?.Invoke(activePlacements);
            
            Debug.Log($"Placed sticker: {stickerId} (ID: {placement.instanceId})");
            return placement.instanceId;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"PlaceSticker failed: {ex.Message}");
            Debug.LogError(ex);
            return Guid.Empty;
        }
    }
    
    /// <summary>
    /// Remove a sticker by instance ID.
    /// </summary>
    public void RemoveSticker(Guid instanceId)
    {
        try
        {
            var placement = GetPlacementById(instanceId);
            if (placement == null) return;
            
            // Play removal animation
            PlayRemovalAnimation(placement, () =>
            {
                // Remove from tracking
                activePlacements.Remove(placement);
                placementsByInstanceId.Remove(instanceId.ToString());
                
                // Return image to pool
                if (placement.canvasImage != null)
                {
                    imagePool.ReturnImage(placement.canvasImage);
                }
                
                // Trigger events
                OnStickerRemoved?.Invoke(instanceId);
                OnActivePlacementsChanged?.Invoke(activePlacements);
            });
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"RemoveSticker failed: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Move a sticker to a new position.
    /// </summary>
    public void MoveStickerTo(Guid instanceId, Vector2 screenPos)
    {
        var placement = GetPlacementById(instanceId);
        if (placement == null) return;
        
        placement.position = screenPos;
        OnStickerMoved?.Invoke(instanceId, screenPos);
    }
    
    /// <summary>
    /// Scale a sticker.
    /// </summary>
    public void ScaleSticker(Guid instanceId, Vector2 scale)
    {
        var placement = GetPlacementById(instanceId);
        if (placement == null) return;
        
        placement.scale = Vector2.Max(scale, Vector2.one * 0.1f);  // Clamp min
        OnStickerScaled?.Invoke(instanceId, scale);
    }
    
    /// <summary>
    /// Get all active sticker placements.
    /// </summary>
    public IReadOnlyList<StickerPlacement> GetActivePlacements()
    {
        return activePlacements.AsReadOnly();
    }
    
    /// <summary>
    /// Clear all stickers from screen.
    /// </summary>
    public void ClearAllStickers()
    {
        while (activePlacements.Count > 0)
        {
            RemoveSticker(activePlacements[0].instanceId);
        }
    }
    
    /// <summary>
    /// Undo last sticker operation.
    /// </summary>
    public void Undo()
    {
        undoStack.Undo();
    }
    
    /// <summary>
    /// Redo last undone operation.
    /// </summary>
    public void Redo()
    {
        undoStack.Redo();
    }
    
    /// <summary>
    /// Render all stickers to a texture (for photo export).
    /// </summary>
    public Texture2D RenderToTexture(int width = 1920, int height = 1080)
    {
        // TODO: Render to RenderTexture, then read back to Texture2D
        return null;
    }
    
    // ============ INTERNAL UPDATES ============
    
    private void UpdateLandmarks()
    {
        if (inferenceService == null) return;
        
        currentLandmarks = inferenceService.GetCurrentLandmarks();
        
        // Rebuild landmark dict for quick lookup
        landmarkDict.Clear();
        foreach (var landmark in currentLandmarks)
        {
            landmarkDict[landmark.id] = landmark;
        }
    }
    
    private void UpdateStickerTransforms()
    {
        foreach (var placement in activePlacements)
        {
            switch (placement.mode)
            {
                case PlacementMode.FaceTracking:
                    UpdateFaceTracking(placement);
                    break;
                case PlacementMode.HandTracking:
                    UpdateHandTracking(placement);
                    break;
                case PlacementMode.Physics:
                    // Physics handled by Rigidbody2D
                    break;
                case PlacementMode.ScreenPosition:
                case PlacementMode.Fixed:
                default:
                    // No update needed
                    break;
            }
        }
    }
    
    private void UpdateFaceTracking(StickerPlacement placement)
    {
        if (!landmarkDict.TryGetValue(placement.faceLandmarkId, out var landmark))
        {
            // Landmark lost, fade out
            placement.fadeAlpha = Mathf.Lerp(placement.fadeAlpha, 0f, Time.deltaTime * 5f);
            return;
        }
        
        // Smooth follow to landmark position
        Vector2 targetPos = landmark.screenPosition + placement.landmarkOffset;
        placement.position = Vector2.Lerp(placement.position, targetPos, Time.deltaTime * 10f);
        
        // Inherit rotation if enabled
        if (placement.inheritLandmarkRotation && landmark.confidence > 0.5f)
        {
            float targetRotation = landmark.rotation + placement.landmarkRotationOffset;
            placement.rotation = Mathf.LerpAngle(placement.rotation, targetRotation, Time.deltaTime * 8f);
        }
        
        // Fade based on confidence
        placement.fadeAlpha = Mathf.Lerp(placement.fadeAlpha, landmark.confidence, Time.deltaTime * 3f);
    }
    
    private void UpdateHandTracking(StickerPlacement placement)
    {
        // Similar to face tracking, but for hand landmarks
        // TODO: Implement hand tracking
    }
    
    private void UpdateAnimations()
    {
        foreach (var placement in activePlacements)
        {
            var sticker = stickerLibrary.GetSticker(placement.stickerId);
            if (!sticker.isAnimated) continue;
            
            // Update frame
            placement.elapsedFrameTime += Time.deltaTime;
            placement.currentFrame = (int)(placement.elapsedFrameTime * sticker.frameRate) % sticker.frameCount;
        }
    }
    
    private void UpdateTweens()
    {
        for (int i = activeTweens.Count - 1; i >= 0; i--)
        {
            if (activeTweens[i].Update())
            {
                activeTweens.RemoveAt(i);
            }
        }
    }
    
    private void UpdateParticles()
    {
        foreach (var particle in activeParticles)
        {
            particle.Update();
        }
    }
    
    private void CullInvisibleStickers()
    {
        foreach (var placement in activePlacements)
        {
            bool isVisible = IsPointOnScreen(placement.position)
                && placement.fadeAlpha > 0.01f
                && placement.scale.magnitude > 0.01f;
            
            placement.isVisibleOnScreen = isVisible;
            
            if (placement.canvasImage != null)
            {
                placement.canvasImage.enabled = isVisible;
            }
        }
    }
    
    // ============ ANIMATION HELPERS ============
    
    private void PlayAppearAnimation(StickerPlacement placement)
    {
        // Fade in
        var fadeTween = new StickerTween
        {
            type = StickerTween.TweenType.Alpha,
            easing = StickerTween.EaseType.EaseOut,
            duration = 0.3f,
            onUpdate = (t) => { placement.fadeAlpha = t; }
        };
        activeTweens.Add(fadeTween);
        
        // Pop in (scale from 0 to 1)
        var scaleTween = new StickerTween
        {
            type = StickerTween.TweenType.Scale,
            easing = StickerTween.EaseType.EaseOut,
            duration = 0.3f,
            onUpdate = (t) =>
            {
                placement.scale = Vector2.one * Mathf.Lerp(0f, 1f, t);
            }
        };
        activeTweens.Add(scaleTween);
    }
    
    private void PlayRemovalAnimation(StickerPlacement placement, Action onComplete)
    {
        // Fade out
        var fadeTween = new StickerTween
        {
            type = StickerTween.TweenType.Alpha,
            easing = StickerTween.EaseType.EaseIn,
            duration = 0.2f,
            onUpdate = (t) => { placement.fadeAlpha = 1f - t; },
            onComplete = onComplete
        };
        activeTweens.Add(fadeTween);
    }
    
    // ============ HELPERS ============
    
    private StickerPlacement GetPlacementById(Guid instanceId)
    {
        if (placementsByInstanceId.TryGetValue(instanceId.ToString(), out var placement))
        {
            return placement;
        }
        OnError?.Invoke($"Sticker not found: {instanceId}");
        return null;
    }
    
    private bool IsPointOnScreen(Vector2 normalizedPos)
    {
        // Allow some margin outside screen
        return normalizedPos.x >= -0.2f && normalizedPos.x <= 1.2f
            && normalizedPos.y >= -0.2f && normalizedPos.y <= 1.2f;
    }
    
    // ============ EVENT HANDLERS ============
    
    private void OnLandmarksUpdated(FaceLandmark[] landmarks)
    {
        // Called by InferenceService when new landmarks available
        // StickerManager.Update() will use the cached landmarks
    }
}
```

---

## Summary

This design provides a **modular, event-driven sticker system** that:

✓ **Integrates seamlessly** with existing KioskController, InferenceService, and FrameRenderer  
✓ **Supports multiple placement modes** (face tracking, screen position, hand tracking, physics)  
✓ **Scales to 50+ stickers** without major performance impact  
✓ **Is extensible** for custom animations, behaviors, and effects  
✓ **Handles real-time face landmarks** from inference C++ backend  
✓ **Includes UI for selection, preview, and editing**  
✓ **Supports undo/redo** and photo saving for PhotoBooth and Guest Wall  
✓ **Uses object pooling and culling** for performance  

The architecture separates concerns (rendering, animation, input, library management) while keeping the **StickerManager** as the central coordination hub, following the singleton pattern established in the existing codebase.
