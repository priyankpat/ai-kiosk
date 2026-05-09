# Sticker Asset Pipeline & Management Design

## Overview

This document defines the complete sticker asset pipeline for the AI Girl kiosk, covering asset format, organization, import/processing, performance optimization, and distribution. Stickers are vector-based or raster overlays that users can apply to their face/body during live capture mode, adding customization and fun to photo booth interactions.

## 1. Sticker Asset Format

### 1.1 Directory Structure

```
Assets/Stickers/
├── _metadata/
│   ├── registry.json              # Master list of all available stickers
│   ├── categories.json            # Category definitions and tags
│   └── themes.json                # Theme pack definitions
│
├── Face/                          # Face overlays (hats, masks, etc)
│   ├── party-hat/
│   │   ├── metadata.json
│   │   ├── sprite.png             # 2048x2048 or atlas reference
│   │   ├── sprite@2x.png          # Retina version
│   │   ├── thumbnail.png          # 256x256 preview
│   │   └── frames/                # If animated
│   │       ├── frame_00.png
│   │       ├── frame_01.png
│   │       └── ...
│   ├── crown/
│   ├── animal-ears-cat/
│   ├── animal-ears-dog/
│   ├── flower-crown/
│   ├── viking-helmet/
│   └── ...
│
├── Eyes/                          # Eye stickers (hearts, stars, etc)
│   ├── heart-eyes/
│   ├── star-eyes/
│   ├── sparkle-eyes/
│   ├── dollar-eyes/
│   └── ...
│
├── Mouth/                         # Mouth stickers (mustaches, lips, etc)
│   ├── mustache-classic/
│   ├── kiss-lips/
│   ├── tongue-out/
│   ├── vampire-fangs/
│   └── ...
│
├── Body/                          # Body and frame overlays
│   ├── flower-lei/
│   ├── photo-frame-ornate/
│   ├── photo-frame-simple/
│   ├── suspenders/
│   ├── lei-garland/
│   └── ...
│
├── Effects/                       # Visual effects (filters, overlays)
│   ├── bokeh-hearts/
│   ├── confetti/
│   ├── bokeh-sparkles/
│   ├── rainbow-effect/
│   ├── glitch-effect/
│   └── ...
│
├── Animated/                      # Looping animation sequences
│   ├── falling-leaves/
│   ├── floating-hearts/
│   ├── sparkling-aura/
│   ├── dancing-confetti/
│   └── ...
│
├── Interactive/                   # Stickers responsive to motion
│   ├── following-eyes/
│   ├── bouncing-face/
│   ├── hand-sparkles/
│   ├── head-tracking-hat/
│   └── ...
│
└── Atlases/                       # Pre-generated GPU atlases
    ├── face_atlas.png
    ├── eyes_atlas.png
    ├── mouth_atlas.png
    ├── body_atlas.png
    ├── effects_atlas.png
    └── atlases_manifest.json
```

### 1.2 Sprite Format & Encoding

**Raster Format:**
- **PNG** with alpha channel (RGBA) for all stickers
- **Resolution**: 
  - Base: 512x512 pixels at 1x DPI (standard touchscreen)
  - Retina (@2x): 1024x1024 pixels for higher-DPI displays
  - Small screens: 256x256 fallback for memory-constrained devices
- **Color Space**: sRGB for correct color display
- **File Size Targets**:
  - Single sticker: < 200 KB (PNG compressed)
  - With @2x: < 500 KB total
  - Animated (8 frames): < 1.5 MB total

**Optimized Texture Atlas:**
- Automatically generated from individual sprites during asset import
- Format: PNG with metadata JSON describing UV coordinates
- Benefits: Single GPU bind per category, reduced draw calls, faster loading
- Generated atlas specs: 2048x2048 or 4096x4096 depending on category size

**Vector Option (Future):**
- SVG source files can be stored alongside PNG exports
- Allows runtime scaling to any resolution
- Requires SVG rasterization in build pipeline
- Store in `_source/` folder, not deployed to runtime

### 1.3 Metadata JSON Format

Each sticker requires a `metadata.json` file in its directory:

```json
{
  "id": "party-hat",
  "name": "Party Hat",
  "description": "Classic colorful party hat",
  "category": "Face",
  "tags": ["festive", "birthday", "celebration", "fun"],
  "themes": ["birthday", "party", "general"],
  "author": "Design Team",
  "version": "1.0.0",
  "license": "proprietary",
  
  "specs": {
    "width_pixels": 512,
    "height_pixels": 512,
    "has_alpha": true,
    "color_space": "sRGB",
    "file_size_bytes": 145230,
    "resolution_variants": ["1x", "2x"]
  },
  
  "placement": {
    "anchor_point": "top-center",
    "default_position": {
      "x_offset_percent": 0.0,
      "y_offset_percent": -0.15,
      "z_depth": 10
    },
    "face_landmarks": [
      "nose_tip",
      "forehead_center"
    ],
    "adjustable": {
      "position": true,
      "scale": true,
      "rotation": true,
      "opacity": true
    }
  },
  
  "animation": {
    "is_animated": false,
    "frame_count": 1,
    "frames_per_second": 0,
    "loop": false,
    "duration_seconds": 0
  },
  
  "interactive": {
    "is_interactive": false,
    "interaction_type": null,
    "response_speed": 0.5,
    "motion_tracking": {
      "follow_head": false,
      "follow_eyes": false,
      "follow_mouth": false,
      "follow_hands": false,
      "rotation_axis": "z"
    }
  },
  
  "performance": {
    "draw_calls": 1,
    "shader_complexity": "simple",
    "estimated_gpu_cost_percent": 0.5,
    "recommended_max_simultaneous": 8
  },
  
  "compatibility": {
    "unity_version_min": "2022.2",
    "quality_levels": ["VeryHigh", "High", "Medium"],
    "min_vram_mb": 50,
    "platforms": ["Windows", "WebGL"]
  }
}
```

### 1.4 Resolution Recommendations

| Device Type | Target Resolution | Use Case |
|---|---|---|
| **Desktop (1080p)** | 1024x1024 (@2x) | Primary target, highest quality |
| **Tablet (1536p)** | 1024x1024 (@2x) | Good detail, reasonable VRAM |
| **Mobile (720p)** | 512x512 (1x) | Fallback, lower bandwidth |
| **Ultra-HD (4K)** | 2048x2048 (4x) | Future-proofing, premium experience |

**Memory Footprint Example:**
- 20 active stickers × 512x512 × 4 bytes (RGBA) = 20.5 MB RAM
- With atlasing: ~5-10 MB (depending on packing efficiency)
- Target budget: < 100 MB VRAM for entire sticker library in memory

## 2. Sticker Categories

### 2.1 Category Definitions

**Face Category:**
- Hats, crowns, headpieces positioned above/on head
- Masks and face shapes
- Animal ears positioned on head
- Tiara and decorative crown variations
- Landmark anchoring: nose_tip, forehead_center, left_ear, right_ear

**Eyes Category:**
- Heart-shaped eyes
- Star-shaped eyes
- Sparkle and twinkle effects
- Color replacements (solid eyes)
- Smiley/angry eyes
- Landmark anchoring: left_eye_center, right_eye_center (both required)

**Mouth Category:**
- Mustaches (various styles)
- Lip stickers (kissy faces, fancy lips)
- Tongues and smiley mouths
- Vampire fangs
- Landmark anchoring: mouth_center

**Body Category:**
- Flower leis and garlands (neck/shoulder placement)
- Photo frames and borders
- Clothing overlays (vests, ties, scarves)
- Props (flowers, balloons)
- Landmark anchoring: shoulder_center or full_body_center

**Effects Category:**
- Particle overlays (bokeh hearts, confetti)
- Color grading overlays
- Light effects (halos, glows)
- Distortion filters (none animated, all semi-transparent)
- Landmark anchoring: none (full-frame overlay)

**Animated Category:**
- Falling leaves/snow
- Floating hearts, bubbles
- Sparkling auras
- Dancing confetti
- All looped, typically semi-transparent
- Landmark anchoring: varies by effect

**Interactive Category:**
- Eyes that follow head tilt
- Eyes that follow hand motion
- Props that bounce to motion
- Accessories that track face position
- Landmark anchoring: varies, may require multiple landmarks per frame

### 2.2 Category Configuration (categories.json)

```json
{
  "categories": [
    {
      "id": "Face",
      "display_name": "Hats & Crowns",
      "emoji": "👑",
      "max_per_photo": 2,
      "sort_order": 1,
      "recommended_max_simultaneous": 2,
      "required_landmarks": ["nose_tip", "forehead_center"]
    },
    {
      "id": "Eyes",
      "display_name": "Eyes",
      "emoji": "👀",
      "max_per_photo": 1,
      "sort_order": 2,
      "recommended_max_simultaneous": 1,
      "required_landmarks": ["left_eye_center", "right_eye_center"]
    },
    {
      "id": "Mouth",
      "display_name": "Mouth",
      "emoji": "👄",
      "max_per_photo": 1,
      "sort_order": 3,
      "recommended_max_simultaneous": 1,
      "required_landmarks": ["mouth_center"]
    },
    {
      "id": "Body",
      "display_name": "Props & Frames",
      "emoji": "🎀",
      "max_per_photo": 3,
      "sort_order": 4,
      "recommended_max_simultaneous": 3,
      "required_landmarks": []
    },
    {
      "id": "Effects",
      "display_name": "Effects",
      "emoji": "✨",
      "max_per_photo": 2,
      "sort_order": 5,
      "recommended_max_simultaneous": 2,
      "required_landmarks": []
    },
    {
      "id": "Animated",
      "display_name": "Animated",
      "emoji": "🎪",
      "max_per_photo": 1,
      "sort_order": 6,
      "recommended_max_simultaneous": 1,
      "required_landmarks": []
    },
    {
      "id": "Interactive",
      "display_name": "Interactive",
      "emoji": "🎮",
      "max_per_photo": 2,
      "sort_order": 7,
      "recommended_max_simultaneous": 2,
      "required_landmarks": []
    }
  ]
}
```

## 3. Import & Processing Pipeline

### 3.1 Asset Import Workflow

**Step 1: Source Preparation**
```
Designer creates/modifies sticker
  ↓
Save as PNG + metadata.json (with version number)
  ↓
Place in Assets/Stickers/{category}/{sticker_name}/
```

**Step 2: Validation Layer**
```csharp
public class StickerAssetValidator
{
    public ValidationResult Validate(string stickerPath)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        
        // Check structure
        if (!File.Exists(Path.Combine(stickerPath, "metadata.json")))
            errors.Add("Missing metadata.json");
            
        if (!File.Exists(Path.Combine(stickerPath, "sprite.png")))
            errors.Add("Missing sprite.png");
            
        // Validate PNG format
        var texture = LoadPNG(Path.Combine(stickerPath, "sprite.png"));
        if (texture.width > 2048 || texture.height > 2048)
            warnings.Add("Resolution > 2048px may use excessive VRAM");
            
        if (texture.format != TextureFormat.RGBA32)
            errors.Add("PNG must be RGBA format");
            
        // Validate metadata
        var meta = JsonUtility.FromJson<StickerMetadata>(
            File.ReadAllText(Path.Combine(stickerPath, "metadata.json")));
            
        if (string.IsNullOrEmpty(meta.id))
            errors.Add("Metadata missing id field");
            
        if (texture.width != meta.specs.width_pixels)
            errors.Add("Metadata dimensions don't match PNG");
            
        // Validate file sizes
        var fileSize = new FileInfo(Path.Combine(stickerPath, "sprite.png")).Length;
        if (fileSize > 500 * 1024)
            warnings.Add($"File size {fileSize/1024}KB exceeds 500KB target");
            
        return new ValidationResult 
        { 
            IsValid = errors.Count == 0,
            Errors = errors,
            Warnings = warnings,
            Metadata = meta,
            Texture = texture
        };
    }
}
```

**Step 3: Thumbnail Generation**
```csharp
public static void GenerateThumbnails(string stickerPath, Texture2D sourceTexture)
{
    // Generate 256x256 preview thumbnail
    var thumbnail = TextureScaler.scaled(sourceTexture, 256, 256, FilterMode.Trilinear);
    
    // Save PNG
    var bytes = thumbnail.EncodeToPNG();
    File.WriteAllBytes(Path.Combine(stickerPath, "thumbnail.png"), bytes);
    
    // Generate @2x variant if base is 512x512
    if (sourceTexture.width == 512 && sourceTexture.height == 512)
    {
        // Upscale using high-quality resampling
        var retina = TextureScaler.scaled(sourceTexture, 1024, 1024, FilterMode.Trilinear);
        var retinaBytes = retina.EncodeToPNG();
        File.WriteAllBytes(Path.Combine(stickerPath, "sprite@2x.png"), retinaBytes);
    }
}
```

**Step 4: Atlas Creation**
- Triggered on import or manually via "Rebuild Atlases" button
- Uses Unity TexturePacker or similar tool
- Creates UV coordinate mapping JSON for each atlas

### 3.2 Validation Rules

**Critical (Errors):**
- PNG must be RGBA format
- metadata.json must be valid JSON
- Sticker ID must be unique within category
- Required face landmarks must exist if category requires them
- File size must not exceed 5 MB

**Warnings:**
- File size > 500 KB suggests optimization needed
- Dimensions not power-of-2 (e.g., 512, 1024)
- Missing thumbnail.png
- Missing @2x variant for base 512x512

**Auto-Fixes:**
- Convert RGB to RGBA by adding full opacity
- Resize non-PoT textures to nearest PoT
- Generate missing thumbnails automatically

### 3.3 Thumbnail Generation Strategy

```
sprite.png (512x512) 
    ↓ [scale 2x]
sprite@2x.png (1024x1024)
    ↓ [scale 0.5x]
thumbnail.png (256x256)
```

- All thumbnails generated on import
- Used for UI preview panels
- Stored with source for quick access
- Bandwidth-efficient for web distribution

### 3.4 Atlas Generation

**Offline Atlas Creation:**
```csharp
public static void GenerateAtlas(string categoryPath)
{
    var stickerDirs = Directory.GetDirectories(categoryPath);
    var sprites = new List<Sprite>();
    var metadata = new Dictionary<string, UVRect>();
    
    foreach (var dir in stickerDirs)
    {
        var pngPath = Path.Combine(dir, "sprite.png");
        var texture = new Texture2D(2, 2);
        texture.LoadImage(File.ReadAllBytes(pngPath));
        
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), 
                                   Vector2.one * 0.5f);
        sprites.Add(sprite);
    }
    
    // Use TexturePacker or custom packing algorithm
    var atlasMaterial = CreateAtlas(sprites, 4096, 4096, out var uvRects);
    
    // Save atlas PNG and metadata
    atlasMaterial.mainTexture.SaveAsPNG(Path.Combine(categoryPath, "../Atlases/", 
                                                      categoryPath.Split('/').Last() + "_atlas.png"));
    
    SaveAtlasMetadata(uvRects, Path.Combine(categoryPath, "../Atlases/", 
                                            categoryPath.Split('/').Last() + "_atlas.json"));
}

public class UVRect
{
    public string StickerID;
    public float X, Y, Width, Height; // Normalized 0-1 coordinates
    public int AtlasIndex;
}
```

**Benefits:**
- Single GPU texture bind per category
- Reduced draw calls: ~7 draw calls (one per category) vs. 100+ individual draws
- Faster loading: Pre-packed optimal layout
- Better memory layout: Improved cache locality

### 3.5 Version Control Strategy

**Git-Friendly Approach:**
```
Assets/Stickers/
├── Face/
│   └── party-hat/
│       ├── metadata.json          [tracked]
│       ├── sprite.png             [tracked via Git LFS]
│       ├── sprite@2x.png          [tracked via Git LFS]
│       └── .gitattributes         [LFS pointers]
```

**Setup Git LFS:**
```bash
git lfs install
git lfs track "Assets/Stickers/**/*.png"
git lfs track "Assets/Stickers/**/*.atlas"
```

**Benefits:**
- Metadata (JSON) changes show in diffs
- Binary assets stored efficiently
- Easy to branch for sticker pack variations
- Supports parallel asset development

## 4. Organization & Discovery

### 4.1 Master Registry (registry.json)

Generated automatically during import/build process:

```json
{
  "version": "2",
  "generated_at": "2026-05-09T15:30:00Z",
  "total_stickers": 127,
  
  "stickers": [
    {
      "id": "party-hat",
      "name": "Party Hat",
      "category": "Face",
      "tags": ["festive", "birthday", "celebration", "fun"],
      "themes": ["birthday", "party", "general"],
      "version": "1.0.0",
      "thumbnail_url": "stickers/Face/party-hat/thumbnail.png",
      "file_size_kb": 142,
      "has_animation": false,
      "is_interactive": false,
      "landmarks_required": ["nose_tip", "forehead_center"],
      "creator": "Design Team",
      "created_date": "2026-01-15T00:00:00Z",
      "modified_date": "2026-05-01T10:00:00Z"
    },
    // ... more stickers
  ],
  
  "categories": [
    { "id": "Face", "count": 18, "display_name": "Hats & Crowns" },
    { "id": "Eyes", "count": 12, "display_name": "Eyes" },
    { "id": "Mouth", "count": 14, "display_name": "Mouth" },
    { "id": "Body", "count": 25, "display_name": "Props & Frames" },
    { "id": "Effects", "count": 20, "display_name": "Effects" },
    { "id": "Animated", "count": 10, "display_name": "Animated" },
    { "id": "Interactive", "count": 8, "display_name": "Interactive" }
  ],
  
  "themes": [
    {
      "id": "wedding",
      "name": "Wedding",
      "description": "For weddings and formal events",
      "stickers": ["flower-crown", "champagne-glasses", "bride-veil", "groom-hat", "love-hearts"],
      "icon": "💍"
    },
    {
      "id": "birthday",
      "name": "Birthday",
      "description": "For birthday celebrations",
      "stickers": ["party-hat", "birthday-cake", "balloons", "confetti", "number-crowns"],
      "icon": "🎂"
    },
    {
      "id": "general",
      "name": "General",
      "description": "Always available stickers",
      "stickers": ["*"],
      "icon": "⭐"
    }
  ]
}
```

### 4.2 Tagging System

**Tag Categories:**
- **Event**: wedding, birthday, anniversary, graduation, holiday
- **Aesthetic**: cute, funny, elegant, whimsical, retro, modern, minimal
- **Season**: summer, winter, spring, fall, halloween, christmas
- **Color**: red, blue, green, gold, silver, rainbow, monochrome
- **Style**: vector, realistic, cartoon, anime, flat, 3d
- **Mood**: happy, silly, romantic, spooky, festive, chill
- **Interactive**: movement, motion-tracking, sound (future)

**Tagging Rules:**
- Every sticker must have at least 1 event tag
- Every sticker must have at least 1 aesthetic tag
- Tags are lowercase, hyphenated
- Create tags.json for autocomplete and validation

```json
{
  "available_tags": {
    "event": ["wedding", "birthday", "anniversary", "graduation", "holiday", "general"],
    "aesthetic": ["cute", "funny", "elegant", "whimsical", "retro", "modern", "minimal"],
    "season": ["summer", "winter", "spring", "fall", "halloween", "christmas"],
    "color": ["red", "blue", "green", "gold", "silver", "rainbow", "monochrome"],
    "style": ["vector", "realistic", "cartoon", "anime", "flat", "3d"],
    "mood": ["happy", "silly", "romantic", "spooky", "festive", "chill"]
  }
}
```

### 4.3 Search & Discovery System

```csharp
public class StickerDiscovery
{
    private StickerRegistry registry;
    
    // Search by tags
    public List<Sticker> SearchByTag(string tag)
    {
        return registry.Stickers
            .Where(s => s.Tags.Contains(tag))
            .ToList();
    }
    
    // Search by theme
    public List<Sticker> GetThemeStickers(string themeId)
    {
        var theme = registry.Themes.First(t => t.Id == themeId);
        if (theme.Stickers.Contains("*"))
            return registry.Stickers; // All stickers
        return registry.Stickers
            .Where(s => theme.Stickers.Contains(s.Id))
            .ToList();
    }
    
    // Search by text (full-text search)
    public List<Sticker> SearchByText(string query)
    {
        var q = query.ToLower();
        return registry.Stickers
            .Where(s => s.Name.ToLower().Contains(q) || 
                       s.Description.ToLower().Contains(q) ||
                       s.Tags.Any(t => t.Contains(q)))
            .ToList();
    }
    
    // Get trending/featured stickers (by date, popularity)
    public List<Sticker> GetFeatured(int count = 10)
    {
        return registry.Stickers
            .OrderByDescending(s => s.ModifiedDate)
            .Take(count)
            .ToList();
    }
    
    // Get stickers for current event (wedding, birthday, etc)
    public List<Sticker> GetContextualStickers(EventType eventType)
    {
        var mapping = new Dictionary<EventType, string[]>
        {
            { EventType.Wedding, new[] { "wedding", "elegant", "romantic" } },
            { EventType.Birthday, new[] { "birthday", "festive", "fun" } },
            { EventType.Corporate, new[] { "minimal", "professional" } },
        };
        
        var tags = mapping[eventType];
        return registry.Stickers
            .Where(s => s.Tags.Intersect(tags).Any())
            .OrderBy(s => Guid.NewGuid()) // Shuffle for variety
            .ToList();
    }
}
```

### 4.4 Pack Management

**Sticker Packs** are curated collections of stickers for specific occasions:

```json
{
  "packs": [
    {
      "id": "wedding-deluxe",
      "name": "Wedding Deluxe Pack",
      "description": "Complete sticker collection for wedding photography",
      "price_usd": 9.99,
      "stickers": [
        "flower-crown",
        "champagne-glasses",
        "bride-veil",
        "groom-hat",
        "love-hearts",
        "wedding-rings",
        "ribbon-bow",
        "rose-bouquet"
      ],
      "theme": "wedding",
      "image": "packs/wedding-deluxe.png",
      "release_date": "2026-01-15"
    },
    {
      "id": "birthday-fun",
      "name": "Birthday Fun Pack",
      "description": "Festive stickers for birthday celebrations",
      "price_usd": 4.99,
      "stickers": [
        "party-hat",
        "birthday-cake",
        "balloons",
        "confetti",
        "number-crowns"
      ],
      "theme": "birthday",
      "image": "packs/birthday-fun.png",
      "release_date": "2026-02-01"
    }
  ]
}
```

## 5. Performance Optimization

### 5.1 Texture Atlasing Strategy

**Problem**: 100+ stickers × 512x512 × 4 bytes = ~200 MB VRAM if all loaded individually.

**Solution**: GPU texture atlasing

**Per-Category Atlas:**
- Face: ~18 stickers → 4096x4096 atlas
- Eyes: ~12 stickers → 2048x2048 atlas
- Mouth: ~14 stickers → 2048x2048 atlas
- Body: ~25 stickers → 4096x4096 atlas
- Effects: ~20 stickers → 4096x4096 atlas
- Animated: ~10 stickers → 2048x2048 atlas
- Interactive: ~8 stickers → 2048x2048 atlas

**Memory Impact:**
```
Without atlasing:  100 stickers × 512x512 × 4 bytes = 200 MB
With atlasing:     7 atlases × 2048x2048 × 4 bytes = ~112 MB
Savings:           44% reduction
```

**Packing Algorithm:**
- Use rectangle packing (e.g., guillotine or strip-packing algorithm)
- Minimize wasted space
- Support padding around sprites to prevent edge bleeding
- Generate UV mapping JSON for runtime lookup

```csharp
public class AtlasPacker
{
    public static AtlasData PackStickers(List<Texture2D> stickers, int maxSize = 4096)
    {
        var packer = new RectanglePacker(maxSize, maxSize, padding: 8);
        var uvRects = new Dictionary<string, UVRect>();
        var result = new List<Texture2D>();
        
        foreach (var sticker in stickers)
        {
            var rect = packer.Insert(sticker.width, sticker.height);
            if (rect == null)
            {
                // Start new atlas
                result.Add(packer.GetAtlasTexture());
                packer = new RectanglePacker(maxSize, maxSize, padding: 8);
                rect = packer.Insert(sticker.width, sticker.height);
            }
            
            uvRects[sticker.name] = new UVRect
            {
                X = rect.X / (float)maxSize,
                Y = rect.Y / (float)maxSize,
                Width = sticker.width / (float)maxSize,
                Height = sticker.height / (float)maxSize,
                AtlasIndex = result.Count
            };
        }
        
        result.Add(packer.GetAtlasTexture());
        return new AtlasData { Atlases = result, UVMapping = uvRects };
    }
}
```

### 5.2 Level-of-Detail (LOD) Strategy

**Quality Levels:**
```csharp
public enum QualityLevel
{
    VeryHigh,  // 2048x2048 or @2x variant
    High,      // 1024x1024 or @2x
    Medium,    // 512x512
    Low,       // 256x256 (thumbnails only)
    VeryLow    // 128x128 placeholder
}
```

**Runtime LOD Selection:**
```csharp
public class StickerTextureLoader
{
    public QualityLevel SelectLOD()
    {
        // Check system specs
        var vramMb = SystemInfo.graphicsMemorySize;
        var gpu = SystemInfo.graphicsDeviceName;
        
        if (vramMb > 8192 && gpu.Contains("RTX")) return QualityLevel.VeryHigh;
        if (vramMb > 4096) return QualityLevel.High;
        if (vramMb > 2048) return QualityLevel.Medium;
        if (vramMb > 1024) return QualityLevel.Low;
        return QualityLevel.VeryLow;
    }
    
    public Texture2D LoadSticker(string stickerId, QualityLevel quality)
    {
        var texturePath = quality switch
        {
            QualityLevel.VeryHigh => $"stickers/{stickerId}/sprite@4x.png",
            QualityLevel.High => $"stickers/{stickerId}/sprite@2x.png",
            QualityLevel.Medium => $"stickers/{stickerId}/sprite.png",
            QualityLevel.Low => $"stickers/{stickerId}/thumbnail.png",
            _ => $"stickers/{stickerId}/thumbnail.png"
        };
        
        return Resources.Load<Texture2D>(texturePath);
    }
}
```

### 5.3 Streaming Strategy

**On-Demand Loading:**
- Load stickers lazily when category is first viewed
- Pre-cache most popular stickers on app startup
- Unload unused categories after 5 minutes of inactivity

```csharp
public class StickerStreamingManager
{
    private Dictionary<string, List<Texture2D>> loadedStickers;
    private Dictionary<string, float> lastAccessTime;
    private const float UNLOAD_TIMEOUT = 300; // 5 minutes
    
    public void OnCategoryViewed(string categoryId)
    {
        lastAccessTime[categoryId] = Time.time;
        
        if (!loadedStickers.ContainsKey(categoryId))
        {
            // Load all stickers for this category
            var stickers = registry.GetCategory(categoryId);
            loadedStickers[categoryId] = stickers
                .Select(s => LoadStickerTexture(s.Id))
                .ToList();
        }
    }
    
    public void UnloadUnusedCategories()
    {
        var now = Time.time;
        foreach (var category in new List<string>(loadedStickers.Keys))
        {
            if (now - lastAccessTime[category] > UNLOAD_TIMEOUT)
            {
                foreach (var texture in loadedStickers[category])
                    Resources.UnloadAsset(texture);
                loadedStickers.Remove(category);
            }
        }
    }
}
```

### 5.4 Memory Budgets Per Category

| Category | Max Stickers | Recommended RAM | Budget per Sticker | Notes |
|---|---|---|---|---|
| Face | 20 | 40 MB | 2 MB | Multiple hats, crowns, ears |
| Eyes | 15 | 30 MB | 2 MB | Various eye styles |
| Mouth | 15 | 30 MB | 2 MB | Mustaches, lips, tongues |
| Body | 30 | 60 MB | 2 MB | Props, frames, accessories |
| Effects | 25 | 50 MB | 2 MB | Overlays, particles, glows |
| Animated | 12 | 36 MB | 3 MB | 8-12 frame sequences |
| Interactive | 10 | 30 MB | 3 MB | Motion tracking overhead |
| **Total** | **127** | **276 MB** | **~2 MB avg** | **Includes atlasing savings** |

### 5.5 Cleanup Strategy

**Automatic Cleanup:**
```csharp
public class StickerCacheCleaner
{
    public void CleanupOnAppPause()
    {
        // When app pauses (minimize, background), unload non-essential textures
        var currentCategory = uiManager.GetCurrentCategory();
        foreach (var category in loadedStickers.Keys.ToList())
        {
            if (category != currentCategory)
                UnloadCategory(category);
        }
    }
    
    public void OnMemoryWarning()
    {
        // Clear oldest/least-used stickers
        var lru = loadedStickers
            .OrderBy(kvp => lastAccessTime[kvp.Key])
            .Take(2) // Clear 2 oldest categories
            .ToList();
            
        foreach (var (category, stickers) in lru)
        {
            UnloadCategory(category);
        }
    }
    
    private void UnloadCategory(string categoryId)
    {
        foreach (var texture in loadedStickers[categoryId])
            Resources.UnloadAsset(texture);
        loadedStickers.Remove(categoryId);
        lastAccessTime.Remove(categoryId);
    }
}
```

## 6. Distribution & Deployment

### 6.1 Packaging Strategy

**Deployment Package Structure:**
```
StickerLibrary.zip (100-150 MB)
├── registry.json
├── atlases/
│   ├── face_atlas.png
│   ├── eyes_atlas.png
│   ├── mouth_atlas.png
│   ├── body_atlas.png
│   ├── effects_atlas.png
│   ├── animated_atlas.png
│   └── interactive_atlas.png
├── thumbnails/ (1-2 MB)
│   ├── face/
│   ├── eyes/
│   ├── mouth/
│   └── ...
└── variants/
    ├── low_quality/ (50 MB) - 256px variants
    └── high_quality/ (200+ MB) - 2048px variants
```

### 6.2 DLC/Pack Downloads (Future)

```csharp
public class StickerPackDownloader
{
    public async Task<bool> DownloadPack(string packId)
    {
        // Download {packId}.zip from CDN
        var url = $"https://cdn.aigirl.app/packs/{packId}.zip";
        var zipPath = Path.Combine(Application.persistentDataPath, $"{packId}.zip");
        
        using (var client = new HttpClient())
        {
            var response = await client.GetAsync(url);
            using (var content = response.Content)
            {
                var bytes = await content.ReadAsByteArrayAsync();
                File.WriteAllBytes(zipPath, bytes);
            }
        }
        
        // Extract to stickers directory
        ZipFile.ExtractToDirectory(zipPath, 
            Path.Combine(Application.persistentDataPath, "stickers"));
        
        // Update registry
        UpdateRegistry(packId);
        return true;
    }
}
```

### 6.3 Update Mechanism

**Version Control:**
- Each sticker has version in metadata.json
- Registry tracks sticker versions
- App can detect sticker updates and prompt download

```csharp
public class StickerUpdateManager
{
    public List<StickerUpdate> CheckForUpdates()
    {
        var remote = FetchRemoteRegistry();
        var local = LoadLocalRegistry();
        var updates = new List<StickerUpdate>();
        
        foreach (var remoteSticker in remote.Stickers)
        {
            var localSticker = local.Stickers.FirstOrDefault(s => s.Id == remoteSticker.Id);
            if (localSticker == null || 
                Version.Parse(remoteSticker.Version) > Version.Parse(localSticker.Version))
            {
                updates.Add(new StickerUpdate 
                { 
                    StickerId = remoteSticker.Id,
                    OldVersion = localSticker?.Version,
                    NewVersion = remoteSticker.Version
                });
            }
        }
        
        return updates;
    }
    
    public async Task ApplyUpdates(List<StickerUpdate> updates)
    {
        foreach (var update in updates)
        {
            // Download and extract updated sticker
            await DownloadSticker(update.StickerId, update.NewVersion);
        }
    }
}
```

### 6.4 Offline vs. Online Libraries

**Offline Library (Bundled with App):**
- ~30-50 essential stickers included in APK/MSI
- Core categories: Face, Eyes, Mouth, basic Body
- Total size: ~50 MB compressed
- Always available, no internet required

**Online Library (Downloaded):**
- Full 127+ sticker collection available
- Optional packs (wedding, birthday, seasonal)
- Accessed on-demand with internet
- Cached locally after first download

**Configuration:**
```json
{
  "sticker_library": {
    "bundled_stickers": 45,
    "bundled_size_mb": 50,
    "auto_download_on_launch": false,
    "cache_location": "{persistentDataPath}/stickers",
    "cdn_url": "https://cdn.aigirl.app",
    "update_check_interval_hours": 24
  }
}
```

---

## Implementation Checklist

- [ ] Create directory structure (Assets/Stickers/{categories})
- [ ] Define metadata.json schema with all required fields
- [ ] Create StickerValidator class for import validation
- [ ] Implement thumbnail generation on import
- [ ] Implement atlas creation tool (offline processing)
- [ ] Create StickerRegistry and registry.json generator
- [ ] Implement tagging system (tags.json)
- [ ] Create StickerDiscovery search system
- [ ] Implement texture atlasing runtime loader
- [ ] Add LOD system based on device specs
- [ ] Implement streaming loader (on-demand + unload)
- [ ] Add memory budget tracking
- [ ] Create cleanup/garbage collection system
- [ ] Setup Git LFS for binary assets
- [ ] Create documentation for asset creators
- [ ] Setup automated asset validation in CI/CD

---

## Notes for Integration with PhotoBooth

The sticker asset pipeline feeds directly into the PhotoBooth system:

1. **During Live Preview**: Stickers loaded from this pipeline are rendered on top of camera feed
2. **During Capture**: Selected stickers are saved with capture metadata
3. **During Portrait Generation**: SDXL portrait generation happens on raw frames (stickers NOT included in AI output)
4. **During Guest Wall**: Stickers shown with saved photos to indicate customizations applied

See **PHOTOBOOTH_STICKER_INTEGRATION.md** for the complete PhotoBooth flow.
