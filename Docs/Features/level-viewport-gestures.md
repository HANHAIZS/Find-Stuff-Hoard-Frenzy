---
id: level-viewport-gestures
title: Fixed-focus pinch zoom and safe courtyard placement
status: Verified
owner: Project
created: 2026-11-24
updated: 2026-11-24
---

# Fixed-focus pinch zoom and courtyard placement

## Goal

Correct the first level's three selected tabletop/bench items, and extend existing viewport presentation with two-finger zoom and editor wheel zoom. Later user steering explicitly removes adding single-finger panning; retain existing levels2-7 panning and add only its 10px drag/click suppression rule. Do not add first-level single-finger movement.

## User-visible behavior

- Move the straw hat11-2 inward onto the bench seat; red drink can5-2 and white paper cup59-11 inward onto the table surface. Preserve all other21 item positions and all24 items' other attributes and all category/order/scale/rotation data.
- Existing single pan remains horizontal-only and bounded in levels2-7. Movement reaching10screen pixels latches a drag; this pointer sequence cannot click even if it returns to its origin. Smaller movement remains eligible for click. First-level movement does not introduce panning, but large pointer motion cannot accidentally collect an item.
- Two or more board-origin fingers zoom background/items/decor coherently from1.0x to2x, default1x. Use the two earliest pressed finger IDs, ignoring extra fingers; ending either selected finger requires all fingers to lift before any further board pan/click/zoom.
- Capture the initial two-finger midpoint on screen as the fixed focal anchor. Pair translation alone produces no pan. Ratio is measured against gesture-start distance and displayed scale, so adding a finger mid-pan does not jump. Smooth unscaled interpolation approaches the target without overshoot.
- HUD/buttons/popups never transform with content. A gesture beginning on HUD/modal is ineligible; a board multi-touch sequence suppresses HUD activation until all contacts release, composing with existing modal/loading gates.
- Editor mouse drag retains the existing per-level policy; wheel zooms at the cursor inside the playable board. Zoom/pan reset to1x/zero on level start/replay. Resize and zoom recalculate horizontal bounds. Where an anchor would violate artwork bounds, edge clamping takes priority; the minimum is the original1x size, so content cannot shrink below its authored presentation. Retain the original full-viewport background and UV extension.

## Out of scope

No first-level single pan, vertical single pan, inertia, rotated view, asset regeneration, UI redesign, input package/dependency change, save/economy changes or new architecture. Do not alter unrelated item shapes (including the newly redrawn hat11-4) by rebuilding all data.

## Ownership and architecture

LevelPinchGesture is a project ViewController presentation-state helper with a small contact/frame API and no Model writes. FirstLevelView captures raw contacts once per frame, routes editor scroll, cancels old pan on pinch, and composes the existing HUD input gate. PortraitScale retains its current room/background UV mapping and adds multiplicative zoom/focal offset, smooth late update and recalculated bounds; background retains identical sampled coordinate mapping; its RawImage continues to fill the viewport. Layout/backdrops/bottom HUD retain the existing viewport. Board/decor use existing room transform; HUD/effects/popups stay in their existing hosts. Commands remain the only gameplay-state mutation path. No new scene component, Canvas, listener, public architecture, Unity package or recurring dependency resolution.

## State and persistence

Only ephemeral gesture/viewport state. Existing saves, level timing and gameplay rules unchanged. Authenticated Level01.bytes changes only the three selected placement positions; the matching courtyard builder recipe is updated. Preserve all other level data and native asset GUIDs.

## UI, assets and lifecycle

Reuse current Pages/Room/Board, Study Background UVs, safe-area HUD and Popups. No scene/prefab YAML changes or new Resources keys. Existing modal/loading/developer gates remain authoritative. Pinch adds a HUD-only interaction hold; closing/releasing it must not release other gates. Cancel input on owner disable, popup/loading/background suspension; held contacts cannot resume until lifted. Replay resets viewport and gesture state. Native level encoding uses the existing codec without copying secret material into code/evidence. Backups and diagnostic JSON stay outside Assets.

## Acceptance criteria

- [x] Exactly the selected three positions change and final captures show plausible contact with table/seat surfaces; all other definition fields and assets preserved.
- [x] Fixed initial midpoint, scale baseline, limits, smooth zoom and earliest-two/extra-finger semantics pass deterministic tests.
- [x] Releasing one finger cannot become a single drag/click; all-up release resets suppression safely.
- [x] Existing single drag honors10px and never clicks after threshold, including return-to-start; no new first-level single pan.
- [x] Native rendered integration verifies coherent background/board zoom, fixed HUD, post-zoom pickup, wheel, bounds and replay.
- [x] Focused tests, existing courtyard/drag/bottom-HUD regressions, Unity compile and conventions pass; independent review has no unresolved important findings.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Placement | Native codec comparison:3 positions only;1167 retained hashes; courtyard-placements.png | Passed |
| Gesture state |5 EditMode contact cases; wheel/pinch clamp1–2x and fixed-focus runtime cases | Passed |
| Layout | Levels1/2/7 native captures, UV alignment, smoothing, bounds and restart | Passed |
| UI/input |8 viewport PlayMode cases, including actual PointerInputModule HUD jitter and modal/lifecycle holds | Passed in Editor |
| Regression |15 focused PlayMode +1 courtyard end-to-end;23 EditMode total | Passed |
| Conventions / compile | Validator, diff check and Unity console | Passed; existing ownership advisory and MCP reconnect warning |

## Definition of Done

- [x] User steering and existing behavior audited; plan recorded.
- [x] Failing tests observed before implementation.
- [x] Three placement corrections and gesture changes complete.
- [x] Native visual/behavior, regression and review evidence recorded.
- [x] Verified spec and Git commit recorded.

## Final evidence and limits

[Verification record](../Evidence/level-viewport-gestures/README.md), [machine-readable checks](../Evidence/level-viewport-gestures/verification.json), and [three-position audit](../Evidence/level-viewport-gestures/placement-verification.json).

Final user steering sets the minimum to1.0x (maximum2x), verified through both pinch and wheel; no below-default background handling remains. Source additions:FirstLevelView.Gestures, LevelPinchGesture, PortraitScale.Zoom and focused tests; existing view/layout partials compose the input and lifecycle gates. Serialized change is only Level01.bytes; builder recipe matches; no scene/prefab/component asset changes or Inspector assignments.

Cached contact/raycast lists and QFramework dependencies avoid recurring asset loads or architecture lookups. Smooth zoom runs in the existing layout component; no new Canvas or independent subscription owner. Physical iPhone multitouch remains unverified; current acceptance is backed by native Unity rendering, real EventSystem checks and contact injection into the production adapter.
