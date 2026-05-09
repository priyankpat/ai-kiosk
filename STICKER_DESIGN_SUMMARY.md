# Sticker System Design — Quick Reference

Two comprehensive design documents have been created for the sticker asset pipeline and PhotoBooth integration. This is a quick-reference guide.

## Documents Created

### 1. DESIGN_ASSET_PIPELINE.md (1,800+ lines)
**Complete sticker asset management system covering creation, import, organization, optimization, and distribution.**

Key sections:
- **Asset Format**: Directory structure, PNG specs, metadata JSON schema
- **Categories**: 7 sticker categories (Face, Eyes, Mouth, Body, Effects, Animated, Interactive)
- **Import Pipeline**: Validation, thumbnails, atlas generation
- **Organization**: Registry, tagging system, search/discovery
- **Performance**: Texture atlasing (44% memory savings), LOD, streaming, cleanup
- **Distribution**: Offline bundles, DLC packs, update mechanism

### 2. PHOTOBOOTH_STICKER_INTEGRATION.md (1,600+ lines)
**Complete PhotoBooth user flow with sticker placement, AI portrait generation, and guest wall display.**

Key sections:
- **Capture Flow**: 8-step user journey from live preview to thank you
- **UI/UX**: Sticker picker, placement controls, adjustment sliders
- **Data Storage**: Metadata format, file organization, regeneration options
- **Performance**: Sticker rendering overhead (~0.5ms per sticker = negligible)
- **Advanced Features**: Undo/redo, animations, physics, guest wall integration

---

## Quick Facts

| Aspect | Detail |
|---|---|
| **Total Sticker Budget** | ~127 stickers across 7 categories |
| **Max per Photo** | 8 stickers (recommended 3-5) |
| **VRAM Usage** | ~276 MB total library; ~30-50 MB loaded per session |
| **Memory Savings** | 44% reduction with texture atlasing |
| **Render Cost** | ~0.2-0.5ms per sticker (negligible) |
| **Portrait Gen Time** | 5-8 seconds (non-blocking, background) |
| **File Size Target** | < 200 KB per sticker PNG |
| **Resolution** | 512x512 base, 1024x1024 (@2x) |

---

## Asset Categories

```
Face (18)          hats, crowns, animal ears, tiaras, masks
Eyes (12)          hearts, stars, sparkles, colors
Mouth (14)         mustaches, lips, tongues, fangs
Body (25)          leis, frames, props, clothing
Effects (20)       bokeh, confetti, glows, distortions
Animated (10)      falling leaves, floating hearts, sparkles
Interactive (8)    following eyes, bouncing props
```

---

## Integration Points

**Asset Pipeline → PhotoBooth:**
1. Sticker textures loaded from atlases
2. Metadata provides position anchors + transformation limits
3. Registry provides sticker IDs, names, descriptions
4. Thumbnails power sticker picker UI

**PhotoBooth → Asset Pipeline:**
1. Sticker performance feedback
2. Usage metrics (popular vs. unpopular)
3. User feedback on sticker fit

---

## Key Design Decisions

### 1. Texture Atlasing
- Reduces draw calls from ~100 to ~7 (one per category)
- Saves 44% VRAM (200 MB → 112 MB)
- Requires offline atlas generation during build

### 2. Metadata JSON Per Sticker
- Defines position anchors, transformation limits, animation
- Enables validation on import
- Allows sticker updates without code changes

### 3. Three-Tier LOD System
- **High**: 1024x1024 (@2x) for RTX 4090+
- **Medium**: 512x512 for standard displays
- **Low**: 256x256 for low-VRAM devices

### 4. Non-Blocking Portrait Generation
- Capture → Freeze frame with stickers → Show preview
- Start SDXL in background (6-8 seconds)
- Display both versions side-by-side when ready

### 5. Undo/Redo for Sticker Placement
- Recorded as `StickerAction` subclasses
- Supports unlimited undo depth
- Clears redo stack on new action

---

## Critical Implementation Files

### To Create (C# Scripts)

**Asset Pipeline:**
- `StickerAssetValidator.cs` - Validation on import
- `StickerAtlasPacker.cs` - GPU atlas generation
- `StickerRegistry.cs` - Master sticker database
- `StickerDiscovery.cs` - Search/filtering
- `StickerStreamingManager.cs` - Load/unload stickers
- `StickerCacheCleaner.cs` - Memory management

**PhotoBooth UI:**
- `PhotoBoothController.cs` - State machine (8 states)
- `StickerPickerUI.cs` - Category tabs + sticker grid
- `StickerAdjustmentUI.cs` - Position/scale/rotation sliders
- `ComparisonViewUI.cs` - Side-by-side raw vs. portrait
- `GuestWallDisplay.cs` - Live photo wall
- `StickerUndoRedoManager.cs` - Action recording

**Data:**
- `StickerInstance.cs` - Single sticker (id, position, transform)
- `CaptureMetadata.cs` - Photo metadata (stickers, filter, images)
- `GuestWallInfo.cs` - Guest consent + registration

### To Create (Assets)

**Stickers Directory:**
```
Assets/Stickers/
├── Face/party-hat/ → metadata.json, sprite.png, sprite@2x.png
├── Eyes/heart-eyes/ → ...
├── Mouth/mustache-classic/ → ...
├── Body/flower-lei/ → ...
├── Effects/bokeh-hearts/ → ...
├── Animated/falling-leaves/ → ...
├── Interactive/following-eyes/ → ...
└── Atlases/ → face_atlas.png, eyes_atlas.png, ...
```

**Configs:**
```
StreamingAssets/
├── stickers/registry.json
├── stickers/categories.json
├── stickers/themes.json
└── stickers/tags.json
```

---

## Sticker Design Guidelines

### Format Requirements
- **PNG RGBA** (not RGB!)
- **512x512** minimum (1024x1024 recommended)
- **< 200 KB** file size (PNG compressed)
- **Power-of-two** dimensions (512, 1024, 2048)
- **Transparent background** (alpha channel)
- **sRGB color space**

### Metadata Requirements (metadata.json)
```json
{
  "id": "unique-sticker-id",
  "name": "Display Name",
  "category": "Face|Eyes|Mouth|Body|Effects|Animated|Interactive",
  "tags": ["event-tag", "aesthetic-tag"],
  "placement": {
    "anchor_point": "top-center|center|bottom-center",
    "face_landmarks": ["nose_tip", "forehead_center"],
    "adjustable": {
      "position": true,
      "scale": true,
      "rotation": true,
      "opacity": true
    }
  },
  "animation": { "is_animated": false },
  "interactive": { "is_interactive": false }
}
```

### Tagging System
**Required:** Event tag (wedding, birthday, corporate, general)
**Recommended:** Aesthetic tag (cute, elegant, funny, etc)
**Optional:** Season, color, style tags

---

## PhotoBooth State Machine

```
LivePreview
    ↓ [User taps sticker button]
StickerSelection [Browse + place stickers]
    ↓ [User taps Capture]
CountdownCapture [2-3 second countdown]
    ↓ [Freeze frame + start SDXL]
Processing [SDXL generation 5-8s]
    ↓ [Generation complete]
ComparisonView [Side-by-side raw vs portrait]
    ↓ [User decides]
SaveDecision [Save/Print/Discard/Try Another]
    ↓ [If Save]
GuestWallRegistration [Optional guest info]
    ↓
ThankYouScreen [Confirmation + QR code]
    ↓
LivePreview [Ready for next photo]
```

---

## Performance Targets

| Metric | Target | Notes |
|---|---|---|
| Live preview FPS | 25-50 fps | With filter + stickers |
| Sticker render cost | < 0.5ms per sticker | Negligible overhead |
| Total sticker overhead | < 4ms for 8 stickers | Won't affect FPS |
| SDXL portrait time | 5-8 seconds | Non-blocking, background |
| UI responsiveness | < 50ms | Touch/keyboard input |
| Memory per category | < 50 MB | Loaded on-demand |
| Cache cleanup | 5 minute timeout | Auto-unload unused |

---

## Integration Sequence

### Phase 2A: LiveFilter with Stickers (MVP)
1. Load asset pipeline code (validators, registry, loaders)
2. Implement sticker picker UI
3. Render selected stickers on top of camera feed
4. Keyboard/touch adjustment controls
5. Save capture with sticker metadata

### Phase 2B: PhotoBooth Comparison
1. Implement state machine (8 states)
2. Start SDXL generation on captured frame
3. Display side-by-side comparison
4. Save both raw + portrait images

### Phase 3: Guest Wall
1. Create guest wall scene
2. Display incoming photos + sticker icons
3. Guest entry form + consent
4. Live real-time updates

### Phase 4: Polish
1. Sticker animations + effects
2. Undo/redo system
3. Performance optimization
4. Error handling + recovery

---

## Common Gotchas

### 1. Sticker Rendering Order
- Stickers render in Z-depth order
- Use `z_depth` in metadata to control layering
- Eyes (z=20) render over Face (z=10)
- Effects (z=5) render behind everything

### 2. Face Landmark Tracking
- Eye stickers require BOTH eye landmarks
- If face partially out of frame, eyes won't track
- Fallback to manual positioning (remove face tracking)

### 3. Metadata Validation
- Empty JSON fields cause parse errors
- Always validate on import
- Auto-generate thumbnails before deploy

### 4. Atlas Packing Efficiency
- Too many small stickers = wasted space
- Minimum 256x256 sprites recommended
- Group by category (different atlases OK)

### 5. Memory Budget Exceedance
- Monitor with `Resources.GetTotalMemoryUsed()`
- Unload categories on memory warning
- Low-end devices may need LOD downgrade

### 6. SDXL Interference
- SDXL generation happens on RAW frames (no stickers)
- Stickers shown in preview (before generation)
- AI doesn't see stickers in portrait generation
- Save sticker metadata separately for reproducibility

---

## Testing Checklist

- [ ] Validate all sticker PNGs on import (format, size, colors)
- [ ] Generate thumbnails automatically on first import
- [ ] Pack stickers into atlases (verify no overlap/bleeding)
- [ ] Test sticker placement with face tracking (eyes, mouth, nose)
- [ ] Test sticker adjustment UI (position, scale, rotation, opacity)
- [ ] Test sticker rendering FPS (should stay 30+ fps with 8 stickers)
- [ ] Test capture flow end-to-end (capture → portrait gen → save)
- [ ] Verify metadata JSON saved correctly
- [ ] Test guest wall display with sticker icons
- [ ] Test on low-VRAM device (LOD fallback)
- [ ] Test memory cleanup (unload unused categories)
- [ ] Profile memory usage across all 7 categories loaded

---

## Next Steps for Implementation

1. **Read both design documents** in full
2. **Create directory structure** under `Assets/Stickers/`
3. **Create metadata.json schema** with all required fields
4. **Implement StickerValidator** for import validation
5. **Implement StickerRegistry** to load registry.json
6. **Add sticker picker UI** to PhotoBooth scene
7. **Implement sticker rendering** on camera feed
8. **Add capture flow** with portrait generation
9. **Test with 5-10 sample stickers** before full asset library

---

## Questions to Ask During Implementation

1. Should animated stickers play during capture or only in preview?
2. How many stickers should be pre-bundled vs. downloadable?
3. Should wedding events auto-suggest relevant stickers?
4. Should we support physics-based sticker interactions (gravity, bouncing)?
5. Should stickers be watermarked in saved photos?
6. How aggressively should we enforce the 8-sticker limit?

---

**Document Locations:**
- Asset Pipeline Design: `/DESIGN_ASSET_PIPELINE.md`
- PhotoBooth Integration: `/PHOTOBOOTH_STICKER_INTEGRATION.md`
- This Summary: `/STICKER_DESIGN_SUMMARY.md`
