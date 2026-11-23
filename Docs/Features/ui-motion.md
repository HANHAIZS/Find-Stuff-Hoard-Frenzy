---
id: ui-motion
title: Shared popup and button motion
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---
# Shared popup and button motion
## Goal
Add consistent time-based motion to all current game popups and visible buttons.
## User-visible behavior
User revision: the five main-menu bottom navigation tabs are excluded from press/rebound animation. Preserve their original selection highlight, size/layout transition and tab routing. Other buttons and every popup keep the shared motion.
Menu Settings, Shop purchase, energy shortage, level settings rail, quit confirmation and result/replay modal open over0.25s at85%→103%→100%, with panel fade and independent backdrop fade. Close over0.15s, fading and shrinking. Existing actual content fit scale remains the baseline. Visible buttons shrink to93% on pointer down, rebound through103% after release and return to their authored scale; keyboard submit pulses too. Disabled controls/backdrops do not animate. Time is unscaled.
## Out of scope
New popup art, routing modes, business/economy/save changes, Foundation package edits, scene/prefab normalization.
## Ownership and architecture
Project ViewControllers/UI owns UiPopupMotion and UiButtonPress presentation components and one-shot binding helper. Existing popup views retain routing and Commands. No model or architecture registration changes. Attach components at owner initialization and runtime button construction, not by per-frame scene scans. Existing Resources keys, lazy caches, scenes and authored prefab values remain.
## Lifecycle and input
Closing invalidates view actions immediately, retains its business gate and backdrop until visual completion, then hides root and notifies its owner once. Owner destruction/disable cancels motion and releases callbacks safely. Reopen cancels pending close without firing the obsolete callback. Fit writers and motion compose through a scale multiplier applied after layout; no in-flight scale recapture as the authored baseline. Loading gates remain higher priority. Button cancel/exit/disable restores scale, never invokes business clicks, and does not consume ScrollRect drag events.

Replace refinement: when a new popup opens in the same host, complete any sibling's pending close immediately before enabling the new popup. This releases only the old window's gate and prevents its settings gate from rejecting the new quit-confirmation action. Ordinary user-requested close still lasts0.15s. No Foundation/router package changes.
## Acceptance criteria
- [x] Every current popup follows the requested time/scale/opacity profile.
- [x] Visible authored/runtime buttons receive press/release feedback once, excluding the five main-menu bottom navigation tabs.
- [x] Reopen, replacement, rapid clicks, loading, timeScale0, disable/destroy and viewport changes preserve input, authored scale and cleanup.
## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Motion rules | Endpoint and time-based tests | EditMode65/65 passed; 85/103/100 endpoints, overshoot bounds and durations verified |
| Runtime | All popup types and button paths, pointer/submit/cancel and gates | Full PlayMode51/51 passed; separate real-menu capture/coverage test1/1 passed. All popup paths and seven levels included |
| Assets/layout | Protected prefab hashes, portrait screenshots | Eight authored prefab hashes unchanged; existing dual-portrait capture tests pass; new12-frame real Settings popup capture and sample CSV inspected |
| Regression | Full EditMode/PlayMode, console and project validator | Edit job3630945f11f24e4aa0fa317f083f7292; Play job89b3c8e0cd924117b7c14ec228dd8d4a; capture361622e3ae9d490fa339baf67212ff37; compile and project conventions pass |
## Definition of Done
- [x] Ownership/lifecycle documented and confirmed behavior implemented.
- [x] Runtime and regression checks recorded; authoring remains preserved.
- [x] Unavailable physical-device and profiling checks reported.

## Evidence and limits
Evidence directory: /Users/zhangshuai/Documents/ChatGPT/Hunt/UiMotion. Includes pre-change controller/test sources, prefab-audit.json, full regression responses, focused runtime response, capture-test.json, twelve frame PNGs, samples.csv and popup-preview.gif. GIF is a reduced-size preview with extra first/last-frame holds; actual motion timing is driven by unscaled delta time. CSV samples are coroutine observations before the next LateUpdate/render, so individual samples may lag that frame's clock.

New components: ViewControllers/UI/UiPopupMotion.cs and UiButtonPress.cs (also contains one-shot UiMotion binding helpers). Attach at existing menu/startup initialization, popup first opening, level ButtonOn and tool-button creation. Six popup paths include the runtime result modal. Lazy Resources keys, popup caches, scene data, sprites/fonts, image fitting and Foundation packages are unchanged. Business mutations stay in existing Commands. Existing close tests now wait0.18s before asserting final gate/hidden state; they do not disable motion or bypass raycasts.

Observed/fixed failures: Unity's missing-component sentinel required explicit Unity null checks when adding CanvasGroups; normal C# null-coalescing did not add them. Runtime test now covers a root without opacity groups. Replacement regression exposed the previous settings gate lingering during the new quit modal; sibling retirement now completes before the new window accepts input, with dedicated replacement and existing quit tests passing.

Performance review: no persistent manager, new Canvas, per-frame scene scans or asset/dependency lookup. Bind scans occur once per initialization/construction; each active motion uses cached transforms/groups and float interpolation. Buttons idle without transform writes after settling. Physical-device touch/multi-touch, hardware keyboard/gamepad behavior and profiler timings remain manual checks; no measured frame-time claim.

## Navigation exemption and settings rail revision — 2026-11-20
At user request MainMenuView binds press feedback with its bottom Navigation subtree excluded. All five tabs retain original selection geometry/highlight animation and routing; other authored/runtime buttons remain bound. PopupMotionCaptureAndMenuButtonCoverage now asserts zero UiButtonPress components under Navigation and exactly one on other eligible controls. Focused10/10 PlayMode including real tab clicks and coverage passed (17445a2f6fde49d788a9a39d494b19c4).

The level settings rail now uses the special bottom-up row sequence in level-settings-sequence.md; its gear is fixed, so whole-panel scaling/fading is disabled only for that rail. Shared dim/lifetime motion and other popup profiles remain active. This supersedes the earlier whole-rail animation description.
