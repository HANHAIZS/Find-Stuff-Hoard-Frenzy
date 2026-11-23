---
id: level-settings-sequence
title: Single-gear sequential level settings
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---
# Single-gear sequential level settings
## Goal
Match the supplied in-level quick settings reference, remove the double-gear appearance and reveal actions bottom to top.
## User-visible behavior
One visible gear at the toolbar position. While open, the popup's gear occupies exactly the HUD gear's location and the covered HUD gear is hidden; restore it only after dismissal completes. Existing art/order remains Exit, Music, Haptics, Sound from bottom to top. Per the supplied unity-settings-popup.zip, each action falls from26 canvas units above its own position, scales from72% to100% with cubic-bezier(.2,1.5,.4,1) overshoot and fades in. Bottom-up entrance staggers65ms, each row lasts0.52s (0.715s total); top-down close staggers45ms, each row lasts0.34s (0.475s total). Dim fades over0.26s. Gear stays at the same position and rotates to-90°/scales to90% over0.45s, restoring on close. The archive's alternate icon artwork, left-top placement and reordered labels are illustrative; this request optimizes the existing effect while preserving the previous explicit layout. Keep toggles, quit confirmation, modal gates, safe-area positioning and cached Resources lifetime. Applies to levels1–7, not main-menu Settings or other popup timings.
## Out of scope
New artwork, new settings, changes to audio/haptic integration or save schema. Main-menu bottom tabs separately exclude press animation per latest user correction.
## Ownership and architecture
LevelSettingsPopupView owns one initialized UiSettingsRailMotion presentation helper; shared UiPopupMotion retains dim/close lifetime with panel scaling/fading disabled for this rail. FirstLevelView controls HUD-gear visibility. PortraitScale aligns rail origin to the existing gear, preserving layers, prefab bindings and Commands. New helper belongs in ViewControllers/UI, no repeated dependency lookup or scene scans.

The revised helper reuses that lifecycle with instance-specific open/close/dim durations; ordinary popups retain0.25/0.15s. It snapshots current transforms for interruption-safe close, caches authored endpoints once, temporarily suspends gear press scaling while driving its transform and restores all cached poses on disable. No archive MonoBehaviour is installed alongside the existing owner. The cubic evaluator belongs to project Utilities/UI and has no model/dependency access.
## Lifecycle and input
Actions become interactable only after their own entrance completes. Closing disables root input immediately, retains existing gate until completion, then restores the HUD gear. Replacement and owner teardown force finish through existing motion lifecycle. Missing-resource failure leaves the original gear visible and retryable. Cache endpoints before animation; do not recapture transient positions/scales. Existing higher loading/quit gates remain effective.
## Acceptance criteria
- [x] Exactly one gear is visible throughout open/close/replacement.
- [x] Four actions reveal bottom-up and retire top-down; final order/art match reference.
- [x] Settings persistence, quit, outside dismissal, Escape, reuse and teardown work.
- [x] Main-menu bottom tabs have no press component; other buttons/popups keep motion.
## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Runtime | Supplied fall/stagger curve, gear feedback, interruption, gates and reuse | Full PlayMode57/57 passed, job ae3c7bfbed8c4d0d843eb4594c2c85bf, including new real-scene capture/gate test and revised paused sequence test |
| Layout | Actual720×1560 and1080×1920 frames; gear alignment |18 entrance frames inspected; hidden HUD gear and popup gear positions match within0.1 world units; settings-open.gif uses actual720px capture frames |
| Regression | Shared motion, all seven scenes, settings/quit/storage, mathematical curve and conventions | Full EditMode succeeded66/66 completed with no failures, job9a9b2b1db96248a9b6f702a2b00da18e (server summary null); full PlayMode passed; console0 errors; Python validator0 warnings |
## Definition of Done
- [x] Scope and ownership implemented and documented.
- [x] Runtime, layout and regression checks recorded.
- [x] Remaining physical-device checks reported.

## Evidence and limits
Current evidence directory: /Users/zhangshuai/Documents/ChatGPT/Hunt/SettingsRailRefinement, containing the supplied reference, pre-change source backups, rail-red.json, rail-full-play.json, rail-full-edit.json, implementation-audit.json, portrait frames and settings-open.gif. Before implementation, the updated test failed because the old row started at0 instead of home+26 (178). Verification caught a floating-point end-frame issue; final completion now snaps all rows to their cached endpoints, keeping the last action usable. The revised paused test also verifies interruption/reopen without a transform jump, restoration, gear90%/-90° endpoint and reverse dismissal order. The real-scene test verifies music mutation, persistence across cached reopen, single gear alignment, blocking until0.475s, reentry rejection and owner-disable cleanup at both portrait sizes.

Changed runtime sources: UiSettingsRailMotion.cs, UiPopupMotion.cs, LevelSettingsPopupView.cs, FirstLevelView.Settings.cs and new stateless Utilities/UI/SettingsRailEasing.cs. The gameplay presentation gate now includes Command-owned SettingsOpen throughout the longer closing interval. Existing settings, quit and storage test waits were updated only for the new level-rail duration. No source art, scene, prefab, Inspector binding, resource key, save schema or Foundation package was edited. The reference's generic standalone scripts/icons are retained outside the project; their timing/curve was adapted into the existing lifecycle.

All transforms/groups are cached once; at most four row evaluations plus the gear curve run per frame only during an animation. No per-frame dependency/scene lookup or new Canvas. Physical-device responsiveness and GPU profiling remain unverified. Earlier implementation evidence is retained under /Users/zhangshuai/Documents/ChatGPT/Hunt/LevelSettingsSequence as history.
