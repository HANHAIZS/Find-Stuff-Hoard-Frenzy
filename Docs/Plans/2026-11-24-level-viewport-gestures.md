# Level viewport and courtyard implementation plan

> Execution: inline in the current Unity-connected checkout using executing-plans. The user directly authorized implementation and subsequent steering; no new approval gate. Keep the live editor's project path and existing codex branch, whose working tree was clean at baseline f56bd8c.

**Goal:** Correct three first-level positions and add fixed-focus pinch/wheel zoom without adding single-finger panning.
**Architecture:** Extend PortraitScale's existing room/background mapping. A deterministic contact reducer selects the earliest pair and owns the multi-touch all-up latch. FirstLevelView adapts actual touch/scroll events and composes HUD gates; existing gameplay Commands stay unchanged.
**Tech stack:** Unity2022.3, uGUI legacy Input/EventSystem, QFramework, existing encrypted level codec.
**Spec:** Docs/Features/level-viewport-gestures.md.

## Constraints and review focus

1.0x–2x, default1x, fixed initial midpoint, earliest two contacts; no pan from pair translation; all-up after primary pair breaks. Retain levels2-7 single pan and add10px cancellation; no new level1 pan. Reuse existing background UV mapping and all HUD authoring. Review HUD-first/second-finger-on-button cases, modal opening mid-gesture, contact-ID reordering/extra touches, resize during smooth zoom, and existing post-zoom item picking/flight effects.

## Task1: Contact reducer and viewport/input integration

- [x] Add minimal contact/frame API and meaningful deterministic EditMode tests; observe a real failed scale/selection/latch assertion.
- [x] Add PlayMode wheel/HUD/anchor/reset and drag/click tests; observe missing scroll/zoom failure.
- [x] Implement earliest-pair selection, fixed midpoint/ratio, extra-finger ignore and all-up hold in LevelPinchGesture.
- [x] Extend PortraitScale with current/target zoom, fixed board-local anchor, unscaled smooth updates, bounds and reset; preserve static default calculations and coherent UV sampling.
- [x] Add FirstLevelView.Gestures adapter; sample real touches once/frame, block HUD through composed gate, suppress single callbacks during multi, retain existing single pan policy and enforce10px latch.
- [x] Verify deterministic and integration tests, native captures, existing horizontal drag, pickup/basket and adaptive HUD regressions. Address failures from evidence, not broad refactoring.

## Task2: Three placement corrections and final verification

- [x] Back up Level01.bytes/builder, decode diagnostic before snapshot and identify exact sprite IDs/placement indices.
- [x] Update only three normalized recipe coordinates and corresponding native encoded placement positions. Preserve all orders, scales, angles, other positions and all shape rings.
- [x] Inspect rendered table/bench crops, solve/replay/Continue first level; adjust within the three selected positions if needed.
- [x] Run convention/compile and targeted regression checks; independent read-only code review, resolve important findings and rerun affected tests.
- [x] Record evidence, source diff/retained hashes and remaining device limits. Mark spec Verified only after checks, then commit the completed change.

## Final steering and outcome

The user changed minimum zoom to1.0x. Both wheel and pinch failed the new minimum assertion before implementation, then passed after clamping to1–2x. All temporary below1x matte/background changes were removed. Final verification:23 EditMode +15 focused PlayMode +1 courtyard end-to-end passed. Evidence:Docs/Evidence/level-viewport-gestures/README.md. Physical-device multitouch is explicitly outside the completed Editor evidence.
