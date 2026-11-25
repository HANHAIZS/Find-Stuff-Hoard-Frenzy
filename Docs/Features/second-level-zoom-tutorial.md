---
id: second-level-zoom-tutorial
title: Second level animated pinch zoom guide
status: Verified
owner: Project
created: 2026-11-25
updated: 2026-11-25
---

# Second level animated pinch zoom guide

## Goal

Teach pinch zoom in level2using an animated glossy white glove. User supplied a pose/direction photograph, a6.22-secondvideo (use first3seconds only) and broom/clock style references.

## User-visible behavior

Show the hand near the center of the playable area, outside HUD/basket/tray bounds. Animate thumb and index spreading diagonally and closing in place, with two curved cyan/white direction arrows, repeating about every1.5seconds. Use unscaled presentation time. Preserve the scene view, HUD and existing1.0–2.0zoom bounds. No dim mask or instruction caption was requested. Idle item hints suspend while the zoom prompt is pending. The guide is noninteractive: actual touches/clicks reach the existing game. Dismiss after a real player pinch or Editor wheel changes the actual zoom factor (0.5%threshold filters touch jitter). Touch-down, pair translation, an ordinary item click, HUD gestures or clamped zoom requests do not dismiss it. Once dismissed, owner re-enable/modal close does not bring it back during this round.

Assumption following level1guide convention: show on every level2entry/restart, no permanent save flag. Other levels do not show it. Modal/loading/pause/owner disable temporarily hide a pending guide and suspend its animation, then restore it without replaying a completed guide.

## Out of scope

New zoom rules, input gates, save schema, autoplay zoom of actual board, new level assets/layouts, new sounds, dim masks or first-level tutorial changes.

## Ownership and architecture

FirstLevelView owns a focused ZoomTutorial partial, scene-local objects and cached Sprite reference. PinchGestureHandGraphic deforms a small textured UI mesh around thumb/index pivots while holding wrist/palm fixed; PinchGestureArrowGraphic renders a simple curved arrow mesh. These are Unity presentation helpers under ViewControllers/Levels. All graphics disable raycasts within existing Guides, no added Canvas/popup. Observe PortraitScale.ZoomFactor, which is updated only by existing user gesture handlers; do not mutate gameplay or zoom from the guide. Existing Commands, settings, terminal/modal/loading and viewport gates remain authoritative.

Asset: Assets/Resources/Sprites/UI/Tutorial/ZoomHand.png; Resources key Sprites/UI/Tutorial/ZoomHand; first-use load only for level2, retain with view, child objects reclaimed with owner. Generated built-in imagegen uses the photograph for pose and broom/clock for rounded glossy white material only. Original PNG/alpha retained; native Unity Sprite importer caps resolution512. Missing asset logs a targeted warning and leaves normal gameplay usable. No offline/network dependency at runtime.

## Acceptance criteria

- [x] Finger separation changes smoothly; wrist stays fixed, arrows follow reference diagonal direction.
- [x] Guide cannot intercept clicks/touches or animate the real board/HUD.
- [x] Actual pinch/wheel zoom dismisses it; touch-only, translation, HUD and clamped zoom do not.
- [x] Hide/resume/restart/every-entry/later-level behavior follows the stated rules.
- [x] Native portrait rendering and relevant viewport/tutorial regressions pass.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Reference | First3seconds sampled at4fps and hand closeups | Inspected |
| Input | Existing raw-contact adapter and real Editor scroll handlers | Passed |
| Presentation | Native mesh/positions, unscaled timing and screenshots | Passed |
| Lifecycle | Modal/pause/disable/restart/every-entry | Passed |
| Conventions | Project validator, native Sprite readback, no new compile errors | Passed |
| Device | Physical touch-device/input/loudness | Unverified |

## Definition of Done

- [x] Native generated Sprite import, animation and scoped tests verified.
- [x] Evidence, prompt provenance, UI layer contract and limitations recorded.
- [x] Scoped Git commit preserves unrelated iOS staged changes.

Performance: one cached Sprite, a24×24textured hand grid and two small arrow meshes, rebuilt only during active presentation. Reuse arrays/objects; no per-frame resource loading, dependency lookup, subscription or model writes. Legacy gameplay fixtures suppress only guide presentation unless opting in, leaving gameplay data unchanged.

Verified2026-11-25:25/25related PlayMode cases passed, job314b330f615c4072ab879439a6c1e3d2. After smoothing arrow edges, all5zoom-guide cases passed again, job06025175640c470f96307e5bf008a37a. Fresh native3portrait captures and8phase animation preview reviewed. Sprite import/readback, convention validation and read-only review passed. Existing Request advisory and Test Framework teardown exception recorded separately. No Inspector binding, scene/prefab or save changes. Physical device/input and mobile performance profiling remain unverified. [Evidence and native animation preview](../Evidence/second-level-zoom-tutorial/README.md).
