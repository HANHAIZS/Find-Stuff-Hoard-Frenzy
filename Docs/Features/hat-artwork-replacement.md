---
id: hat-artwork-replacement
title: Replace the APK-derived hat with approved Western-style artwork
status: Verified
owner: Project
created: 2026-11-24
updated: 2026-11-24
---

# Approved hat artwork replacement

## Goal

Replace the old APK-derived hat at Assets/Sprites/Level02/Items/11-4.png with the user-approved ivory Panama-style hat with a charcoal band, generated with the built-in imagegen tool. Source: /Users/zhangshuai/Documents/ChatGPT/Hunt/HatReplacement/11-4-approved-source.png. The old artwork is removed from runtime content, with recovery outside Assets and in Git.

## User-visible behavior

The courtyard first level renders the approved new hat in its existing position, orientation and visible width. Its click and coverage geometry follows the new transparent silhouette. Picking, category, counts, stash, baskets, win and Continue behavior remain unchanged.

## Out of scope

No other item/background/UI redesign, level-data remapping, importer policy changes, new gameplay features, runtime code or Foundation modifications. Do not regenerate the approved artwork.

## Ownership and architecture

Content-only change owned by project presentation and level authoring. No changes to Commands, Models, Systems, Events, Utilities or architecture. Use existing Sprite GUID, direct Level01 presentation reference and existing authenticated level encoding. Load/cache/destruction continue under the per-level presentation lease. Editor-only deterministic crop/downsample fits the approved high-resolution source into the original 153x108 sprite canvas with transparent padding, preserving aspect ratio. Rebuild only the affected shape rings and compensate its scale to retain visible width; preserve other definition fields.

## State and persistence

No save version, wallet, progression, order, timer or state mutation changes. Existing regression fixtures use MemorySaveStore.

## UI, scene and Inspector impact

Only Assets/Sprites/Level02/Items/11-4.png and the affected shape/placement in Assets/Levels/Level01.bytes may change under Assets. Retain .meta GUID 2e8d142ab5b94c4e9654257db53c82c0, all importer settings, presentation/scene references, Canvas hierarchy, Pages/HUD/Popups ordering, gates, authored geometry and callbacks. This is a board item under existing Pages, not a new modal or Resources key. No additional load, subscription or allocation in runtime paths. Unity native import/outline APIs process the texture; no textual edits to scene, prefab or asset YAML.

## Recovery and failure

Backup: /Users/zhangshuai/Documents/ChatGPT/Hunt/HatReplacement/before-replacement.zip. Git baseline e1eca53. Reject nontransparent/corrupt source or invalid outlines before writing level data. Preserve original source for subsequent authoring; no network or SDK dependency.

## Acceptance criteria

- [x] Approved artwork replaces the old PNG at the same GUID/path; old PNG bytes no longer occur in Assets.
- [x] Output preserves alpha, aspect ratio and existing visible width; click rings fit final alpha.
- [x] All other Assets files, Sprite importer, presentations and levels 2-7 remain unchanged.
- [x] First-level playthrough, stash collection, win/replay and Continue pass existing focused regression.
- [x] Native import and model readback, Unity compilation and project validator pass.

## Verification matrix

| Boundary | Required evidence | Result |
| --- | --- | --- |
| Source / texture | Source hash, dimensions, alpha and native importer readback | Passed; same GUID/importer; 153x108 transparent PNG |
| Geometry | New outline and unchanged unrelated definition fields | Passed; 29 vertices, 99.14% alpha32 overlap, 146 design-unit visible width |
| Protected data | Byte hashes and GUID reverse-reference check | 1867 protected files unchanged; only Level01 consumes this Sprite |
| Runtime | Existing courtyard end-to-end PlayMode regression | 1/1 passed after final outline update; 3/3 presentation EditMode checks passed |
| Conventions / compile | Project validator and Unity compile state | Passed with existing ownership advisory; no scripts changed, zero final Console errors |

## Definition of Done

- [x] Approved design and asset ownership recorded; external backup saved.
- [x] Sprite replaced and geometry updated without unrelated asset changes.
- [x] Native and focused runtime verification passed.
- [x] Evidence recorded and Git commit created.

## Final evidence

Docs/Evidence/hat-artwork-replacement contains source provenance/prompt, hashes, final alpha/geometry comparison and native/test readback. The native default outline expanded beyond the new alpha; it was replaced with an Editor-derived simplified alpha32 contour (29 vertices, 99.14% IoU). This is less geometry than the original hat and adds no runtime work. Only PNG content and Level01 shape22/placement22 scale changed; placement position/rotation, 23 other shapes and all orders remain unchanged. No source C# changes, scene/prefab/presentation edits, model/save migrations or Inspector work remain. Targeted existing tests cover actual pointer collection of all 24 objects, stash collection, victory, replay and Continue to Level02; no new tests mirror the asset replacement. Device layouts and Player builds are outside this content-only change.
