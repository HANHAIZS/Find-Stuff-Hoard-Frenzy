---
id: new-three-levels
title: New three levels
status: Verified
owner: Project
created: 2026-11-27
updated: 2026-11-27
---

# New three levels

## Goal
Insert the delivered three levels into the live project and retain all seven original levels.

## User-visible behavior
Import the supplied 20261127 three-level package as levels 1–3; shift all existing seven levels to 4–10 without changing their encrypted data, artwork, resource paths, or 900-second budgets. New levels contain 43/75/70 instances and last 180/240/240 seconds. Preserve source order, storageType per instance, mirrored and nonuniform transforms (except five user-approved size corrections in the first two levels), source clickable polygon outlines, and all repeated-category order entries. Third background alone is scaled 1.15; items retain their original transforms. Map all category captions to English.

Retire the old first-level four-ball guide everywhere. Show the existing second-level pinch guide only on new level 2. Keep the freeze tool and other currently locked tools locked. Fill the full portrait viewport with the square scene background, using horizontal exploration like the original seven levels; no large dark bars. Preserve uniform item scale, vertical item clearance, pinch zoom and horizontal drag. Do not modify menu proportions or quality settings.

User approved resetting only level progress to new level 1. Migrate progress envelope v1 to v2 once, retaining a backup through the existing Save service; v2 resumes normally. Coins, energy, settings and other save slots remain byte-for-byte untouched. Retain existing valid-backup recovery; preserve unrecoverable corrupt saves and protect future-version saves from replacement.

## Ownership and architecture
Project-owned LevelDefinition adds optional time and artwork layout metadata; absent metadata retains legacy behavior. LevelModel uses positive authored time or 900 seconds. ProgressRepository owns v1→v2 migration through Foundation ISaveMigration; no Foundation package changes. LevelCatalog identifies 10 levels and maps legacy visual policies. Existing Commands/Systems continue handling clicks, occlusion, orders, storage and navigation.

Editor ThreeLevelImportBuilder converts delivery JSON, creates native LevelPresentation assets and updates the light catalog using AssetDatabase APIs. Assets/Sprites/ImportedThreeLevels/{Items,Backgrounds} contains supplier PNG Sprites. Source JSON lives under Assets/Art/DesignImports/ThreeLevels/Data. New encrypted definitions live at Assets/Resources/Levels/NewLevel01..03.bytes; new presentation keys Levels/Presentations/NewLevel01..03. Old Level01..07 keys and GUIDs stay stable and catalog maps these to levels 4–10. ResourcesLevelPresentationProvider owns first-use per-level loading and leases; no startup preload.

FirstLevelView and PortraitScale own square layout; Pages contains board and background, HUD and Guides keep their current semantic hosts. No new modal, input gate, or sorting owner. Existing background extensions and courtyard shadows follow legacy identity. Sprite assets remain non-readable, mipmaps off, no lossy compression, source-size import up to 4096.

## Failure and recovery
Importer validates all references, instance totals, source types and order quantities before replacing native assets; rerunning is idempotent and retains existing asset GUIDs. Delivery data has no executable runtime code imported. Runtime loader rejects malformed/missing presentations through its existing failure path. Future and unrecoverable corrupt progress saves retain current protected failure behavior; a valid backup can recover a corrupt primary through the existing Save service. New save migration validates legacy progress before resetting it.

## Verification matrix
- EditMode: 10 catalog entries; new counts, exact transforms, instance storageType, repeated orders, English labels and times; legacy original data hashes; migration once, backup, corrupt/future protection and other slot preservation.
- PlayMode: new1/2/3 and shifted4/5 load; old ball guide absent; pinch guide only new2; click/occlusion/storage unchanged; initial geometry clear of HUD; background scale independent; timer display and old 900-second fallback.
- Unity compilation and focused regressions; project convention validator; portrait screenshots. Final scene stopped. Physical iOS profiling remains a device check.

## Out of scope
No Blender, new generated art, IAP changes, quality/resolution changes, publishing or commits.

## Acceptance criteria
- [x] New1–3 source data and budgets with five approved size corrections, old1–7 shifted to4–10 unchanged.
- [x] Full-screen artwork with no black bands, correct independent background3 scale and accessible pan extents.
- [x] Four-ball guide absent, pinch guide only new2, tools stay locked.
- [x] Progress resets once; other save slots preserved.

## Definition of Done
- [x] Compilation, focused runtime tests and project conventions pass.
- [x] Evidence includes exact native asset checks, original definition hashes and both portrait screenshots.
- [x] Review findings addressed and physical-device profiling limitation reported.

## Decision log
2026-11-27: User explicitly requested full-screen adaptation like the later seven levels, replacing the initial square-fit surround. Use the existing full-viewport RawImage with matching world UVs and clamped edge continuation. Items remain uniform and pan bounds expose both sides.

2026-11-27: User requested shrinking the two oversized first-level gold-rim cups and one watermelon peel. Placement indices17/36 (sprite2004-8) use0.22× source scale; index40 (sprite1015-3) uses0.25×. Keep position, rotation and mirror signs. Collider/occlusion automatically use the same placement scale. Supplier source JSON stays untouched and reimport reapplies these corrections.

2026-11-27: User requested shrinking second-level purple folded cloth and watermelon peel. Placement71 (sprite1002-1) and73 (sprite1015-3) use0.25× source scale; preserve centers, angles and mirror signs.

2026-11-27: User requested the same zoom rules as the seven existing levels. All ten levels use FirstLevelView.Gestures, LevelPinchGesture and PortraitScale.Zoom: actual two-finger focus zoom, Editor wheel zoom,1–2× limits, smooth interpolation, fixed HUD, all-up input latch and replay reset. Verify new1/2/3 against legacy10 using real gesture/wheel handlers rather than calling only the layout directly.

## Verification evidence (2026-11-27)

See [verification.json](Evidence/new-three-levels/verification.json). Compilation and project conventions pass;182/182 EditMode tests pass. Runtime checks use injected stores for payments and actual gameplay gesture/pointer handlers. Signed-device sandbox payment and physical memory profiling remain manual checks; Verified describes the implemented and locally verified boundary.

## Click diagnostic — 2026-11-28

Initial order/stash pickup test passes on1–3 (6 pickups). Added EventSystem first-hit raycast, handler ownership and PointerDown→PointerClick coverage for initial view, wheel zoom, both drag directions and post-pinch release (15 successful pickups). Both PlayMode tests pass; no whole-level click failure reproduced. Existing geometric occlusion intentionally blocks covered items. This diagnostic adds tests only; physical touch hardware is outside the Editor run. Evidence: [click-audit-20261128.json](Evidence/new-three-levels/click-audit-20261128.json).

## No-revival solvability verification — 2026-11-28

Searched exact live BoardGeometry sample masks with the actual three active orders, sequential replacement/repeated categories, automatic stash refill and failure at seven stored items. Replayed the found paths through EventSystem pointer pickups in PlayMode: all43/75/70 items collected, RemainingCount0, empty stash, Won, no time expiry. No revival, tool, time extension or coin spending. Peak stash for these paths:0/3/6. Automated playback elapsed29.26/41.18/47.95 seconds versus180/240/240 budgets. These timings do not estimate human first-play speed and peak counts are not claimed optimal. All3 tests pass. Evidence: [no-revive-verification-20261128.json](Evidence/new-three-levels/no-revive-verification-20261128.json); reproducible item sequences in no-revive-route01..03.json.

## Native placement audit — 2026-11-28: rendering-size defect found

Independent comparison against the original delivery ZIP's native level prefabs, JSON, PNGs and metadata confirms all188 placement positions, root angles, root mirror/nonuniform scales, sprite identities and draw ordering (with five later user-requested scale overrides). However, the native prefabs include a SpriteSize child that normalizes9 high-resolution Sprite assets to displayWidth/displayHeight. Import rendering uses raw Sprite.rect dimensions and omitted this normalization.12 placed instances are affected:6 in level1,5 in level2,1 in level3. Five were manually shrunk later;7 additional instances retain unintended visual enlargement. Source collider points are already display-normalized, so current image and click shapes do not match. Previous source-transform and successful-click tests missed this rendering/collider correspondence. Status returned to Verifying; no placement/gameplay fix applied during the requested audit. See [placement-audit-20261128.json](Evidence/new-three-levels/placement-audit-20261128.json).

Additional unrequested visual size differences: level1 green trousers2001-8, purple scarf2001-3, blue-white cloth2003-4; level2 grill brush1009-6, spatula1009-3, white towel1021-4; level3 blue-white cloth2003-4. Fullscreen aspect adaptation and independent1.15× background remain valid and separately tested.

## Authorized display-size repair — 2026-11-28

User requested repair after native-prefab audit. Add optional LevelShape.displaySize carrying the supplier displayWidth/displayHeight; legacy zero retains Sprite.rect size. Keep original display-space collider points. Restore original root transforms for all unadjusted instances. Preserve the five user-approved current visual sizes by converting their scale from raw-PNG units to display-size units, axis by axis. This enlarges their incorrect tiny clickable footprints to match the approved artwork, without shrinking those props again. Rebuild only new1–3 data/presentations through the existing native importer. Positions, rotations, ordering, source PNGs, original seven levels and background3 scale1.15 stay intact. Verify data, rendered rects/corners, click paths and no-revival completion after changed collision footprints.

## Display-size repair verification — 2026-11-28

LevelShape.displaySize and board Image rects now use the supplier display canvas. Legacy zero metadata retains original Sprite.rect sizing. Unadjusted instances retain original root transforms and collider points; five approved visual exceptions have per-axis raw/display scale conversion so their visible dimensions stay the same while clickable footprints align. Independent recomputation across188 instances finds no unexpected visual size, position, rotation, identity, category or outline differences. Seven original encrypted definitions remain byte-identical to HEAD.185/185EditMode and10/10new-level PlayMode tests pass, including rendered-rect checks, raycast pickup after gestures and complete188-click no-revival runs. Repaired paths peak at3/3/6 stash slots; elapsed30.63/41.07/48.00 seconds under180/240/240 budgets. Independent review found no actionable issues. See [display-size-repair-20261128.json](Evidence/new-three-levels/display-size-repair-20261128.json). Earlier audit findings and pre-repair0/3/6 paths above are historical and superseded by these repaired results.

Legacy courtyard pickup/shadow/replay regression also passes (job232f275a228049e7aad262f7ffd8cdc0). Editor stopped with no compilation or Console errors.
