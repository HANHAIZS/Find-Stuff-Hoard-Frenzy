---
id: hobby-room-fourth-level
title: Hobby room inserted as fourth level
status: Verified
owner: Project
created: 2026-12-01
updated: 2026-12-01
---

# Hobby room fourth level

## Goal
Insert the approved hobby room as fourth level.

## User-visible behavior
Import the latest saved hobby-room composition as level 4, 100 independent objects, 30 boxes with equivalent activation progression and 300 seconds. Keep its authored coordinates, sizes, occlusion order, per-instance storageType and repeated order entries. Serialize the verified browser activation sequence into the Unity global queue, retaining each box category/count; source order remains preserved in SourceLayout.json. Shift old levels 4–10 to 5–11; preserve their encrypted content, Sprite references and GUIDs. Levels 1–3 remain identical. No Blender or browser-extension control.

## Ownership and architecture
Editor HobbyRoomImportBuilder converts the frozen editor JSON/catalog/outline data to project LevelDefinition and native Sprite/LevelPresentation assets. LevelCatalog and GameplaySceneMigration identify 11 levels and preserve legacy visual identity. Existing QFramework Commands, LevelModel, LevelSystem and presentation provider own all runtime interactions; no Foundation changes.

## State and persistence
Keep player progress; migrate version 3 to 4 by incrementing completedThrough >= 4 once, so existing completed legacy content stays completed. Progress through levels 1–3 stays unchanged. Coins, energy and settings are untouched. Preserve corrupt/future-save protections. Do not reset real player data during verification.

## Assets, UI and Inspector impact
Source authoring data: Assets/Art/DesignImports/HobbyRoom/Data. Independent new PNG Sprites: Assets/Sprites/HobbyRoom. Reuse identical finished Sprite IDs when available. Fold catalog-local transforms into placements, retain logical displaySize separately from raw PNG pixels and use matching polygon outlines. Runtime encrypted asset: Assets/Resources/Levels/NewLevel04.bytes (existing CHL1/AES-CBC/HMAC format). Presentation key: Levels/Presentations/NewLevel04. Native assets/catalog updated only through Unity Editor APIs. Existing layout, pan, zoom and HUD owners stay unchanged; no prefab hierarchy or modal changes.

## Failure and recovery
Preflight category/order quantities, matrices, missing artwork, identity and hashes before installing. Back up affected files/native assets outside Assets. Reruns preserve GUIDs and do not shift levels twice. Authentication rejects modified encrypted bytes. Keep old content source paths stable. Offline data is local. No SDK, publishing or build changes.

## Verification matrix
Native asset and encryption readback; actual Unity command replay; isolated progress migration; convention gate.

## Acceptance criteria
- [x] Frozen saved revision and all source transforms retained by conversion; every original reused artwork hash matches.
- [x] New level validates as 4, 100 objects, 30 boxes, 300 seconds, English labels, real encrypted envelope.
- [x] Levels 1–3 unchanged; old4–10 now5–11 with original encrypted hashes; all next-level links correct.
- [x] Progress migration once, future/corrupt protections unchanged; wallet untouched.
- [x] Unity compilation, focused EditMode tests and actual LevelSystem pickup route pass without tools/revival.
- [x] Runtime portrait placement, click and HUD clearance checked; device-only checks reported separately.
- [x] Project conventions pass.

## Performance considerations
100 objects use the existing per-level loading lease; no startup preload or global per-frame lookups. Keep textures non-readable, no mipmaps/lossy platform compression. No effect, purchase, save reset, build or TestFlight changes.

## Out of scope
No SDK, purchases, effect changes, builds, TestFlight uploads or real save reset.

## Definition of Done
All required local checks above pass with evidence; limitations and physical-device checks remain explicit. Local checks completed; physical iPhone execution and manual timing are not part of this local import verification.

## Verification evidence — 2026-12-01

See [evidence](Evidence/hobby-room-fourth-level/native-replay-result.json) and [Unity screenshot](Evidence/hobby-room-fourth-level/runtime-level04.png).
- 24/24 focused EditMode tests pass, including progress v3→v4 once and unchanged other save slots; 1/1 PlayMode test loads the live fourth level with 100 independent images, 300 seconds and full background.
- Real StartLevelCommand and PickLevelItemCommand replay all100 items through Unity BoardGeometry/LevelSystem, ending Won without tools/revival; 3 active boxes,7 available stash slots, peak6. Replay uses an isolated memory store and restores the prior architecture; no real save reset.
- 10,722 transformed polygon points match the approved source within0.000021 artwork pixels. 46 PNGs reuse identical finished Sprites;37 PNGs imported independently, plus background.
- Original first3 presentation files identical; legacy7 native files differ only in levelId/nextLevel; all original11 native meta files unchanged. Existing original level resources and paths preserved.
- Existing authenticated CHL1/AES-CBC/HMAC encoder reused; modified ciphertext rejected by test. Source authoring JSON is outside Resources; live runtime uses NewLevel04.bytes.
- Unity global refill queue is adapted from the browser activation sequence; all30 source box categories and quantities retained, without altering any item placement.
- Project convention validation passes with one pre-existing MenuNavigationSystem ownership warning. No new compiler errors.
- No build/TestFlight upload, physical-device play or human completion-time claim.
