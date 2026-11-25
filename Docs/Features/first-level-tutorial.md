---
id: first-level-tutorial
title: First level four-ball spotlight tutorial
status: Verified
owner: Project
created: 2026-11-25
updated: 2026-11-25
---

# First level four-ball spotlight tutorial

## Goal

Implement the confirmed first-level four-ball spotlight sequence.

## User-visible behavior

User requests a dim mask everywhere except the Balls basket and one highlighted ball, plus a generated white glossy downward arrow above that ball, moving slowly vertically in place. User confirmed guiding all four balls before ending, and showing the guide on every entry into level1. Start with the supplied teal hollow ball236-6, then the other Balls items in reverse authored draw order. The four images, board placements, basket art and existing pickup/arrival animation remain unchanged. No new instruction text is requested.

## Ownership and architecture

Existing shared Gameplay scene FirstLevelView owns the scene-local presentation and input restriction in a focused partial. TutorialSpotlightGraphic is a small Unity presentation mesh, not a business System or second Canvas. A nonmutating LevelSystem query validates the real topmost hit/coverage/current category before the existing PickLevelItemCommand; all actual pickups continue through that Command. No save field, new completion state or extra reward. Each restart resets presentation to the model’s four balls; each successful arrival advances the pointer to a remaining ball. Fourth arrival removes mask/arrow. Suspension hides it under other modals/loading and restores progress afterwards; disable/focus/pause cancels visual movement and owner destruction destroys it. If targets or arrow cannot be initialized, restore normal input, never leave a blank blocker.

Generated white arrow uses imagegen with the user’s alarm-clock/broom images as style references (rounded glossy white plastic, subtle pale blue shading). Final Sprite Assets/Resources/Sprites/UI/Tutorial/DownArrow.png, Resources key Sprites/UI/Tutorial/DownArrow. Load once on first level1 use; retain with view, no per-frame resource calls. Source image and full prompt/tool provenance in evidence. Native TextureImporter owns Sprite/alpha settings. No UI prefab or scene text edits.

Guide runs within existing Guides layer and uses dynamic native RectTransform bounds for full-screen coverage and both cutouts, so it follows safe-area fitting/resolution changes. Basket cutout remains visible during ball flight; the source-ball window and arrow hide while busy. Flying item remains in the existing Effects layer above the dim. Other balls/HUD/tool buttons are blocked. The mesh lets current-ball hits pass through, and the view rechecks exact source hit before sending a pickup command. Zoom/drag and idle auto-hints suspend during the guide. Existing countdown semantics are preserved. Other levels have no guide. Existing Popups, loading and application gates take priority.

## Acceptance criteria

- [x] First ball is236-6; only target and Balls basket are undimmed, arrow white/transparent and vertical unscaled bob.
- [x] Only exact current target can be collected; HUD/other item/drag/zoom cannot bypass it.
- [x] Four distinct ball arrivals update0/4through4/4then restore ordinary play.
- [x] Every restart/entry shows it even after completion; level2+never shows it.
- [x] Suspend/reopen, owner cancellation, missing presentation/targets and safe-area/resolution changes do not leave blockers or stale holes.
- [x] Compile, focused native PlayMode/real input, rendered screenshot and convention checks pass.

Legacy test fixture LoadLevel defaults to suppressing just the scene-local tutorial presentation via its private end method; gameplay state is untouched. Guide tests opt in. This keeps existing level/audio/gesture fixtures independent of a newly introduced first-time interaction gate, without a production test switch. No device build/performance sweep is implied by Editor tests.


## Out of scope

Other tutorial stages, tutorial save flags, altered level layouts/categories/countdown, extra rewards, changes to other levels, new Canvas/popup or Foundation package changes.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Gameplay input | Actual EventSystem clicks, four-ball sequence, wrong-item/HUD blocking, viewport lock | Passed |
| Lifecycle | Restart/every-entry, owner disable/pause/modal, later levels | Passed |
| Visual | Native portrait captures, two cutouts, unscaled vertical arrow | Passed |
| Conventions/compile | Project validator and Unity Console | Passed |
| Device | Physical iPhone visual/input check | Unverified |

## Definition of Done

- [x] QFramework roles, Resources ownership, lifecycle and failure behavior verified.
- [x] Native asset import, input/visual tests and appropriate feature regressions pass.
- [x] Evidence and remaining device limits recorded; scoped Git commit preserves unrelated changes.

Verified2026-11-25:30/30native PlayMode cases passed, including all5new tutorial cases and relevant courtyard/viewport/category/audio regressions. Real4ball input, release after4arrivals, lifecycle/restarts, native circular/rounded windows and unscaled arrow verified. Three portrait screenshots reviewed. Conventions pass with existing Request advisory; no new compile errors; known runner teardown exception recorded separately. Read-only review approved. No scene/prefab changes or new Canvas. Physical device and full Device Simulator preset sweep remain unverified. [Evidence and preview](../Evidence/first-level-tutorial/README.md).
