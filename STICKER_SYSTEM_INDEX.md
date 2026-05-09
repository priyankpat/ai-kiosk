# Sticker System Design — Complete Index

## Three Design Documents Created

### 1. **DESIGN_ASSET_PIPELINE.md** (1,117 lines, 33 KB)
Complete sticker asset management system covering creation, import, organization, optimization, and distribution.

**Key Sections:**
- Sticker Asset Format (directory structure, PNG specs, resolution tiers, metadata JSON)
- 7 Sticker Categories (Face, Eyes, Mouth, Body, Effects, Animated, Interactive)
- Import & Processing Pipeline (validation, thumbnail generation, atlas creation)
- Organization & Discovery (registry, tagging, search system, theme packs)
- Performance Optimization (texture atlasing = 44% memory savings, LOD system, streaming)
- Distribution & Deployment (offline bundles, DLC packs, update mechanism)

**Code Examples Included:**
- `StickerAssetValidator` - Validates PNG format, metadata, file sizes
- `StickerDiscovery` - Full-text search, tag filtering, theme browsing
- `AtlasPacker` - GPU texture atlasing for draw-call optimization
- `StickerStreamingManager` - Load/unload stickers on-demand
- `StickerCacheCleaner` - Memory management and garbage collection
- `StickerPackDownloader` - DLC and update mechanism

**Read this for:** Architecture decisions, asset organization, performance targets, memory budgets

---

### 2. **PHOTOBOOTH_STICKER_INTEGRATION.md** (1,163 lines, 38 KB)
Complete PhotoBooth user flow with sticker placement, AI portrait generation, and guest wall display.

**Key Sections:**
- 8-Step Capture Flow (live preview → sticker selection → capture → portrait generation → comparison → save → guest wall → thank you)
- UI/UX Design (sticker picker with categories, live placement adjustments, keyboard shortcuts)
- Data & Storage (metadata JSON format, file organization, regeneration options)
- Performance Considerations (sticker rendering ~0.5ms = negligible, SDXL non-blocking)
- Advanced Features (undo/redo, animations, time-based effects, physics-based collisions)
- Guest Wall Integration (live photo display, sticker icons, consent management)

**Code Examples Included:**
- `PhotoBoothController` - 8-state state machine
- `TouchInteractionHandler` - Mobile/touch gesture support
- `StickerUndoRedoManager` - Action recording and replay
- `StickerAnimationController` - Bounce, spin, pulse, float animations
- `StickerCollisionDetector` - Physics-based sticker interactions
- `GuestWallDisplay` - Live incoming photo wall

**Read this for:** User flow, UI/UX decisions, capture mechanics, guest wall system

---

### 3. **STICKER_DESIGN_SUMMARY.md** (341 lines, 11 KB)
Quick-reference guide to both design documents with checklists, quick facts, and integration sequence.

**Includes:**
- Quick facts (127 stickers, 8 max per photo, 44% memory savings)
- Asset categories overview (Face, Eyes, Mouth, Body, Effects, Animated, Interactive)
- Integration points between Asset Pipeline and PhotoBooth
- Key design decisions (atlasing, metadata, LOD, non-blocking portrait gen, undo/redo)
- Critical implementation files (15 C# scripts to create)
- PhotoBooth state machine diagram
- Performance targets and testing checklist
- Common gotchas and next steps

**Read this for:** Overview, quick lookup, integration planning, quick reference

---

## How These Documents Relate

```
DESIGN_ASSET_PIPELINE.md          PHOTOBOOTH_STICKER_INTEGRATION.md
   (Sticker Creation)                    (Sticker Usage)
        ↓                                      ↑
   ┌────────────────────────────────────────────────┐
   │                                                  │
   │  Directory: Assets/Stickers/                   │
   │  - Metadata: {id, position, animation, etc}   │
   │  - Textures: PNG sprites + atlases             │
   │  - Registry: Master list of all stickers       │
   │                                                  │
   │  ↓ PhotoBooth loads →                         │
   │                                                  │
   │  - Sticker picker UI (registry + thumbnails)   │
   │  - Live placement & adjustment (metadata)      │
   │  - Capture with sticker metadata              │
   │  - Guest wall with sticker display             │
   │                                                  │
   └────────────────────────────────────────────────┘
                    ↑ feedback ↓
         (Performance metrics, user data)
```

---

## What You Need to Implement

### Phase 1: Asset Pipeline (4-6 weeks)
**Priority: HIGH** - Foundational work that unblocks PhotoBooth

```
Week 1-2:
  - [ ] Create directory structure (Assets/Stickers/{categories}/...)
  - [ ] Define metadata.json schema (with validation)
  - [ ] Create 5 sample stickers (test workflow)
  - [ ] Implement StickerAssetValidator
  - [ ] Implement StickerRegistry loader

Week 2-3:
  - [ ] Implement StickerAtlasPacker (GPU atlasing)
  - [ ] Create registry.json generator
  - [ ] Implement StickerDiscovery (search/filtering)
  - [ ] Test LOD system (512x512, 1024x1024, 256x256)
  - [ ] Create 20-30 additional stickers

Week 3-4:
  - [ ] Implement StickerStreamingManager (load/unload)
  - [ ] Implement StickerCacheCleaner (memory management)
  - [ ] Setup Git LFS for binary assets
  - [ ] Performance profile & optimize

Week 4-5:
  - [ ] Build complete sticker library (100+ stickers)
  - [ ] Tagging system (event, aesthetic, season, color, style)
  - [ ] Theme pack creation (wedding, birthday, corporate)
  - [ ] CI/CD asset validation

Week 5-6:
  - [ ] Documentation for sticker creators
  - [ ] DLC pack setup (optional, future-proofing)
  - [ ] Testing on low-VRAM devices
```

### Phase 2: PhotoBooth Integration (3-4 weeks)
**Priority: HIGH** - User-facing capture flow

```
Week 1:
  - [ ] Create PhotoBoothController (state machine)
  - [ ] Implement PhotoBooth scene layout
  - [ ] Live camera feed + filter display
  - [ ] Sticker picker UI (category tabs, grid)

Week 2:
  - [ ] Sticker placement on camera feed
  - [ ] Position/scale/rotation/opacity sliders
  - [ ] Keyboard shortcuts & touch gestures
  - [ ] Real-time preview with selected stickers

Week 3:
  - [ ] Capture flow (countdown → SDXL → comparison)
  - [ ] ComparisonViewUI (side-by-side raw + portrait)
  - [ ] Metadata JSON generation & storage
  - [ ] Save/print/discard decision flow

Week 4:
  - [ ] Undo/redo system (StickerUndoRedoManager)
  - [ ] Guest wall display integration
  - [ ] Guest entry form + consent
  - [ ] Testing & optimization
```

### Phase 3: Advanced Features (2-3 weeks)
**Priority: MEDIUM** - Polish & enhancement

```
  - [ ] Sticker animations (bounce, spin, pulse, float)
  - [ ] Time-based keyframe animations
  - [ ] Physics-based collisions (optional)
  - [ ] Sticker recommendations by event type
  - [ ] Print watermarking
  - [ ] Analytics & telemetry
```

---

## Key Numbers to Remember

| Metric | Value | Source |
|---|---|---|
| Total Stickers | 127 | Asset Pipeline |
| Max per Photo | 8 (recommended 3-5) | PhotoBooth UX |
| VRAM Total | ~276 MB library | Performance section |
| VRAM Loaded | ~50 MB per session | Streaming strategy |
| Memory Savings (atlasing) | 44% reduction | Optimization |
| Sticker Render Cost | ~0.5ms each (negligible) | Performance |
| Portrait Gen Time | 5-8 seconds (non-blocking) | PhotoBooth |
| File Size Target | < 200 KB per PNG | Asset Format |
| Base Resolution | 512x512 | Asset Format |

---

## C# Scripts to Create

### Asset Pipeline (6 scripts)
1. `StickerAssetValidator.cs` - Import validation
2. `StickerAtlasPacker.cs` - GPU texture atlasing
3. `StickerRegistry.cs` - Master sticker database
4. `StickerDiscovery.cs` - Search and filtering
5. `StickerStreamingManager.cs` - Load/unload management
6. `StickerCacheCleaner.cs` - Memory management

### PhotoBooth UI (6 scripts)
1. `PhotoBoothController.cs` - State machine orchestrator
2. `StickerPickerUI.cs` - Category tabs and sticker grid
3. `StickerAdjustmentUI.cs` - Position/scale/rotation controls
4. `ComparisonViewUI.cs` - Side-by-side raw vs. portrait
5. `GuestWallDisplay.cs` - Live incoming photo wall
6. `StickerUndoRedoManager.cs` - Action recording

### Data Models (3 scripts)
1. `StickerInstance.cs` - Single placed sticker
2. `CaptureMetadata.cs` - Photo with metadata
3. `GuestWallInfo.cs` - Guest registration

### Advanced Features (optional, 4 scripts)
1. `StickerAnimationController.cs` - Animations
2. `StickerCollisionDetector.cs` - Physics
3. `StickerRecommendationEngine.cs` - Smart suggestions
4. `TouchInteractionHandler.cs` - Mobile gestures

---

## Integration Checklist (Before ProductionReady)

```
ASSET PIPELINE:
  - [ ] Directory structure created
  - [ ] Metadata JSON schema defined
  - [ ] 10 test stickers imported successfully
  - [ ] Registry.json auto-generated
  - [ ] Atlases packed without errors
  - [ ] Thumbnail generation working
  - [ ] Git LFS configured for PNG files
  - [ ] Validation catches bad imports
  - [ ] Streaming loads/unloads on schedule
  - [ ] Memory budget monitored
  - [ ] 100+ final stickers added
  - [ ] Themes and tags applied

PHOTOBOOTH:
  - [ ] State machine transitions work
  - [ ] Sticker picker UI responsive
  - [ ] Placement adjustments smooth
  - [ ] Capture → portrait generation flow
  - [ ] Comparison view displays both images
  - [ ] Metadata saved with each photo
  - [ ] Save/print/discard paths implemented
  - [ ] Guest wall displays incoming photos
  - [ ] Undo/redo functional
  - [ ] Keyboard shortcuts working
  - [ ] Touch gestures functional (mobile)

PERFORMANCE:
  - [ ] Live preview: 30+ fps with 8 stickers
  - [ ] Sticker rendering: < 4ms overhead
  - [ ] Memory: < 300 MB peak usage
  - [ ] Portrait generation: 5-8 seconds
  - [ ] No UI lag during interactions
  - [ ] Cleanup on low-memory warning
  - [ ] Tested on RTX 4090, 4080, 3090

QUALITY ASSURANCE:
  - [ ] All sticker formats validated
  - [ ] Metadata JSON malformation handled
  - [ ] Error messages user-friendly
  - [ ] Recovery from missing assets
  - [ ] Works offline (bundled stickers)
  - [ ] Works with internet (DLC packs)
  - [ ] Tested on multiple screen sizes
  - [ ] Tested with gamepad/keyboard
  - [ ] Tested with touch/mouse
```

---

## Related Project Documents

- **PROJECT_STATUS.md** - Overall kiosk status
- **INFERENCE_PIPELINE.md** - C++ inference engine design
- **UNITY_SETUP.md** - Unity project setup guide
- **NEXT_STEPS.md** - Model compilation instructions

---

## Quick Start

1. **Read this document first** for overview (5 min)
2. **Read STICKER_DESIGN_SUMMARY.md** for quick reference (10 min)
3. **Read DESIGN_ASSET_PIPELINE.md** for asset creation workflow (30 min)
4. **Read PHOTOBOOTH_STICKER_INTEGRATION.md** for capture flow (30 min)
5. **Start Phase 1:** Create directory structure and sample stickers (1-2 weeks)

---

## Questions About the Design?

Review specific sections:
- **"How are stickers organized?"** → DESIGN_ASSET_PIPELINE.md § 1.1
- **"What's the capture flow?"** → PHOTOBOOTH_STICKER_INTEGRATION.md § 1.1
- **"How much memory do stickers use?"** → DESIGN_ASSET_PIPELINE.md § 5.4
- **"How are stickers stored?"** → PHOTOBOOTH_STICKER_INTEGRATION.md § 3
- **"What happens during portrait generation?"** → PHOTOBOOTH_STICKER_INTEGRATION.md § 4.2
- **"How do I make a sticker?"** → DESIGN_ASSET_PIPELINE.md § 1.2 + § 1.3

---

**Created:** 2026-05-09  
**Status:** Complete Design, Ready for Implementation  
**Effort Estimate:** 8-10 weeks total (Asset Pipeline + PhotoBooth + Polish)
