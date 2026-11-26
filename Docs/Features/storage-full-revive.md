---
id: storage-full-revive
title: Continue a full-stash failed round by returning the first three items
status: Verified
owner: Project
created: 2026-11-21
updated: 2026-11-26
---

# Continue a full-stash failed round by returning the first three items

## Goal

Integrate the imported storage-full failure artwork with paid continuation and menu navigation.

## User-visible behavior

On storage-full failure, show the imported Out of Space artwork as a functional popup. Clicking the 900-coin action deducts 900 once, removes the first three currently occupied stash entries in order, restores those exact item IDs on the board at their authored positions/scale/rotation and continues the same round. Remaining stash entries compact, orders and progress, energy, definition and camera pan remain unchanged. With fewer than 900 coins, the purchase button immediately opens MainMenu with Shop selected; no insufficient-coins notice, charge or revival occurs. Close (including Escape) returns to MainMenu with the round still failed, no charge and no restart.

## Out of scope

- Art redesign, new images or sliced art; the supplied page has no exported slices, so use the existing cover and transparent button hotspots.
- Time-expiry failure, automatic revive, replay/next/win changes, more purchases or new gameplay systems.

## Ownership and architecture

- Command: `ReviveFromStorageFullCommand` orchestrates a guarded request to LevelSystem.
- Model: LevelModel owns remaining-item flags/count and stash ordering; add internal item restoration.
- System: LevelSystem validates full-stash failure, guards reentrancy, uses cached WalletSystem to spend once and restore three entries. WalletSystem owns coin mutation/persistence with existing retry/SaveNotice behavior.
- ViewController: `StorageFullFailurePopupView` implements the existing IUiPopupView contract, validates/caches references and forwards callbacks; `FirstLevelView.StorageFullFailure` lazily loads, registers, reuses and tears down the popup under the existing Popups owner. No new architecture or global manager.
- No new events/utilities, save schema, SDK or Foundation package changes.

## UI, prefab, scene, and Inspector impact

- New production prefab: `Assets/Resources/Prefabs/UI/Popups/StorageFullFailurePopup.prefab`; Resources key `Prefabs/UI/Popups/StorageFullFailurePopup`, serialized on FirstLevelView. First failure loads it; subsequent failures reuse the instance, owner destruction unregisters and destroys it.
- Exact root children: DimBackground and PopupContent; no Canvas. The existing source cover at `Assets/Sprites/UI/Lanhu/StorageFullFailure/Cover.png` is directly referenced by PopupContent. The imported draft and Lanhu bindings remain untouched.
- PopupContent uses 660x1434 design coordinates preserving the source aspect. Transparent Close and Clear buttons align to the source illustration; 900 caption stays authored in the cover. Popup view fits the content and backdrop to current safe viewport, listens only while open and owns existing UiPopupMotion entrance/exit.
- Layer: existing `FirstLevelView` Popups under Safe Area/Layers; existing UiPopupRouter Replace, Canvas/sorting owner and page/popup/loading gates. No independent Canvas, input gate or root hierarchy outside the target.
- Failed LevelStatus blocks game commands. FirstLevelView GameplayModalOpen additionally includes this popup through its closing animation; settings, drag, keyboard/gamepad and board input remain blocked until closed. Resume calls existing RenderState to reactivate original board items rather than recreating them.
- Missing/bad prefab preserves failure and existing result-modal fallback; no spending occurs. Loading gates disable popup actions. Close navigation failure keeps the failed popup available.
- Existing scenes/Inspector references, source draft, art, victory/replay and unrelated UI controls are protected. No text edits to Unity serialized assets.

## Integrations, failure and persistence

- User confirmed 900-coin cost, insufficient balance opens Shop, upper-right Close returns to main scene with failure preserved.
- Duplicate/reentrant calls cannot charge again without another full-stash failure. Playing/Won/non-full-failure, loading or other active menu gates reject without mutation.
- Wallet saves use the existing repository and pending persistence retry; no cloud/server or device payment flow.
- Disable/destroy/replacement completes popup animation, unregisters routing and releases only its existing owner gate; teardown does not spend or revive.

## Performance

- Cache dependencies on initialization; resolve Command dependencies only on execute setup. No per-frame Resources/model/system lookup or board reconstruction.
- Keep existing source texture settings. One first-use Resources prefab reference; no startup residency, extra Canvas or generated image.

## Acceptance criteria

- [x] EditMode tests prove exact IDs/order/count restoration, 900 cost/persistence, unchanged orders/energy/definition, repeat/invalid/loading/insufficient rejection and coin-observer reentrancy.
- [x] PlayMode raycast tests prove real button clicks, page gates, resumed board transforms and progress, insufficient-balance Shop navigation, Close-to-MainMenu failure, first-use/reuse and owner cleanup.
- [x] Production prefab has valid bindings/root shape/no Canvas; portrait art and hotspots checked at 720x1560 and 1080x1920.
- [x] Focused and existing EditMode/PlayMode suites run; failures named if any.
- [x] Convention validation passes, Unity compiles without new errors, changed dependency lookups inspected and fresh review findings resolved.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Logic and wallet | StorageFullReviveTests | 8/8 focused; complete EditMode suite 74/74 passed |
| Popup interaction | StorageFullRevivePlayModeTests | All six tests passed in the complete 63/63 PlayMode run |
| Prefab structure | UiPrefabValidator with project Popup profile | Valid; no Canvas; profile dim alpha 0.97 |
| Conventions | validate_game_foundation_project.py | Passed with zero warnings |
| Portrait and lifecycle | Real EventSystem hit tests and dual-portrait captures | 720x1560 and 1080x1920 captures checked; loading rejects stale callbacks |
| Regression | Complete project EditMode and PlayMode suites | EditMode 74/74; PlayMode 63/63 after both review fixes |

## Definition of Done

All acceptance evidence recorded, state owned by Commands/Systems/Models, original source and unrelated authored assets preserved, new popup/resource lifetime documented, no unchecked required behavior, status Verified only after proof. No real device claim.

## Latest user steering

Insufficient balance purchase opens the Shop page directly. Close opens the Home page. Both retain Failed and do not spend/revive. This supersedes earlier popup-retention wording.

## Navigation refinement and evidence

- Real click tests found the original navigation completion hard-coded Home. OpenGameSceneCommand now accepts an optional MenuTab (default Home); MenuNavigationSystem selects it only after successful menu scene loading. Insufficient-coins purchase requests Shop; Close requests Home. No insufficient-coins notice or premature tab switch is emitted.
- Missing-resource recovery test first reproduced a blocked Page after revival, caused by the old fallback Result Modal. The owner now retires that fallback only after the real popup opens successfully; the complete PlayMode suite verified this fix.
- Original failure source draft and cover image are preserved. Production Popup has only DimBackground/PopupContent root children, no Canvas, and valid serialized Close/Clear controls. Project Profile dim alpha is 0.97.
- Evidence captures: [720x1560](Evidence/storage-full-revive/StorageFull-720x1560.png), [1080x1920](Evidence/storage-full-revive/StorageFull-1080x1920.png).


## Independent review and fixes

- Reviewer found a disabled/re-enabled failed-level dead end. The extended real-click reuse test first failed because the popup did not reopen. Initialized full-stash failures now reopen ShowResult on OnEnable when not loading, retaining the same popup instance and round.
- Reviewer found UI-level coin-notification reentrancy: after charging exactly 900, a synchronous second button callback could navigate to Shop before the first revival completed. A new PlayMode test first reproduced a pending unexpected scene load. Purchase and menu-exit entries now share a guard acquired before inspecting balance and released in finally; internal navigation occurs only within the accepted action.
- Screenshot verification now writes a unique path and waits for that exact new file, preventing stale captures from satisfying a later run.
- The reviewer did not run Unity/device or actual Escape input. Real Unity regression evidence is recorded separately; Escape uses the same guarded Home action as Close. No physical-device claim is made.
- Final EditMode suite after review fixes: 74/74 passed. Final PlayMode suite passed 63/63 after both review fixes. Status is Verified on this evidence.

## State and persistence

No save schema change. Wallet coin writes use the existing SaveStore/pending retry policy. Round restoration changes only the first three board flags/count, stash entries and Failed→Playing status; placements, orders, progression and energy remain intact.

## Changed files and assets

- New: Commands/Levels/ReviveFromStorageFullCommand.cs; ViewControllers/Levels/StorageFullFailurePopupView.cs; ViewControllers/Levels/FirstLevelView.StorageFullFailure.cs.
- Modified: Models/Levels/LevelModel.cs; Systems/Levels/LevelSystem.cs; Systems/Wallet/WalletSystem.cs; Systems/Menu/MenuNavigationSystem.cs; Commands/Menu/OpenGameSceneCommand.cs; FirstLevelView.cs; FirstLevelView.Settings.cs.
- New production resource: Assets/Resources/Prefabs/UI/Popups/StorageFullFailurePopup.prefab; no scene or existing prefab/Inspector reference changes.
- Tests: StorageFullReviveTests.cs and StorageFullRevivePlayModeTests.cs. No startup loads, new Canvas, vendor package edits or art generation. Dependency lookups are limited to initialization and Command execution setup.


## Final verification (2026-11-21)

- Complete project EditMode: **74 passed / 74**, no failed or skipped tests.
- Complete project PlayMode: **63 passed / 63**, no failed or skipped tests, including all six storage-full UI scenarios and the two reviewer-reproduced regressions.
- Before implementation, 8/8 core and 3/3 initial UI tests failed for missing capability. Navigation completion and fallback-gate issues were each reproduced before fixing. Reviewer regressions both failed before fixes and passed in the final suite.
- Two portrait captures are generated with unique filenames, visually inspected and copied to the evidence links above. Full-viewport input shielding, safe-area hotspot bounds, stale loading callbacks, same-instance reuse, disable/re-enable recovery and real EventSystem button clicks are covered.
- Project conventions: zero warnings; project popup validator: valid. All changed dependency lookups reviewed: initialization or Command setup only. Existing scene/prefab/settings hashes are unchanged, source artwork/draft unchanged. No additional runtime art texture or startup loading was added.
- No outstanding important review findings. The temporary before-file backups, ledger and full JSON results remain under `/private/tmp/storage-full-revive`; this project has no Git repository, so no commit/branch was created.
- No real-device verification claimed. Actual Escape-key event synthesis was not run; its dispatch uses the same guarded Home action verified by the Close-button tests.

## Failure popup presentation and Home transition —2026-11-26

Replace the production flattened opaque1320×2868cover/transparent hotspots with independently visible UI pieces: existing common blue background/title/inset/close/green button/coin, MikadoBlack text and the previously supplied transparent broom source. Keep Resources key and owner/router/cost/revive/Shop/failure rules. Source Cover/draft remain untouched. Dim alpha.58; fit the actual popup bounds with safe margins; stronger.34s entrance(.76→1.06→1) and.20s exit. Clear/Close buttons animate visible art with.88press/1.06rebound; action waits.11s so quick taps remain visible and repeat taps cannot double-act.

Returning Home (and insufficient-balance Shop) closes the popup while a lazy transient cross-scene Blockers curtain fades out.22s, holds opaque through actual scene readiness, then fades into MainMenu.28s. UiSceneFade owns its own temporary overlay Canvas/sort32760 above other UI, persists only across this transaction, blocks input and is destroyed on completion/failure. It does not write Models or bypass navigation Commands. Failure reveals/restores the existing popup without charge; disable/destroy cancels pending button actions. No global prefab/profile/shader/other-popup behavior changes; existing motion helpers gain opt-in parameters with unchanged defaults. Native prefab authoring only. Verify actual art press/popup animation/opacity, no black baked-cover residency, real fade phases and failure/Shop/revive/disable flows, plus iPhone safe-area checks.

Read-only review refinement: readiness/failure callbacks are exception-isolated and the transient fade root is destroyed in a coroutine finally block, so an exceptional callback cannot leave a persistent black input blocker. Unavailable navigation restores the same failed popup, preserving coins; focused injection checks cover both paths.


## Presentation verification (2026-11-26)

This update supersedes the historical flattened-cover, alpha 0.97 and transparent-hotspot presentation above. The resource key, 900-coin rule and restored item identities remain unchanged. The production prefab now references independent visible sprites and live MikadoBlack text, with a full-screen alpha 0.58 dim.

- StorageFullRevivePlayModeTests: **9/9 passed**, job `ad9654da514e49f4b15d7bed8c7bfd4c`. Covers visible button press, entrance overshoot, covered scene activation and fade removal, purchase/reuse/disable, insufficient-balance Shop, navigation rejection recovery and exception cleanup. The prior run passed all product assertions but exposed a duplicate test-cleanup scene name; unique cleanup names fixed that test-only issue.
- Shared UiMotionPlayModeTests: **5/5 passed**; four-device native popup-layout test: **1/1 passed**, from job `4fc9ad7f618a4dc3ae23cc901b9ee0e5`. No production code changed after that run. Devices: iPhone 11, 12 mini, 13 Pro Max, 14 Pro. Full-screen dim bounds and safe-area button bounds checked; iPhone 11 native capture visually inspected.
- [Verification record](../Evidence/storage-full-polish/verification.json), [iPhone 11 render](../Evidence/storage-full-polish/AppleiPhone11.jpg). Foundation validator passed with the existing MenuNavigationSystem ownership advisory. Authored source/docs whitespace and native output checks passed. Unity compiled; existing Test Framework BackgroundWatcher teardown exception is recorded separately from passing tests. No physical-device claim.
- Changed boundary: StorageFullFailurePopup.prefab and StorageFullPopupBuilder; StorageFullFailurePopupView and FirstLevelView.StorageFullFailure; opt-in UiButtonPress/UiPopupMotion settings; new transient UiSceneFade controller; focused PlayMode/layout tests and UI ownership documentation. Broom source is copied byte-for-byte from the supplied transparent image; original Cover and imported draft are preserved.
- Performance: no new startup loads. One small broom texture belongs to the first-use popup dependency; the fade Canvas exists only during navigation and releases itself. Model/system/utility dependencies remain cached during initialization. Editor fast-play options remain enabled with DisableDomainReload and Scene Reload retained.


## Failure return loading artwork and matched popup feedback (2026-11-26)

User requests the existing MainMenu→Gameplay transition artwork replace black intervals on both storage-full and time-expired returns. Preserve current storage-full .11s press, .22s reveal, actual navigation/readiness wait, .28s dismissal; do not impose the entry transition's .85s progress minimum. Extract the authored MainMenu Blockers/Transition subtree into Resources/Prefabs/UI/FailureSceneTransition via native Editor APIs, retaining original background/logo/progress art and layout. UiSceneFade remains the transient cross-scene input blocker; load only this small prefab on demand, show progress to 90% during reveal, hold below 100% until destination is ready, then 100% while dismissing. No black fallback: missing/invalid transition resource rejects navigation and leaves the existing failure popup actionable. Exceptions/rejected navigation retain existing cleanup/recovery. No scene loading rules, cost, saves or startup preload changes.

Timeout presentation matches StorageFullFailurePopup: .58 dim, .34s elastic entrance (.76→1.06→1), .20s close, .22s opacity fade, visible .88 press/1.06 rebound and .11s delayed action with cancellation/reentrancy protection. Preserve title/alarm/10-minute copy/900 price and current layout. Both Home and insufficient-balance Shop paths use the same transition, retaining failed state/coins. Exact native bounds and focused PlayMode navigation/revive/callback failure/shared-motion tests verify behavior; no physical device claim.


User reference refinement: both failure popup dims now use **black alpha 0.85** (15% background transmission), matching the supplied darker modal reference. This supersedes alpha 0.58 above. Popup contents remain fully opaque; transition artwork and timing are unchanged.


Final user steering: all game popup masks use the actual MainMenu Settings dim, **black alpha 0.97**, superseding the intermediate 0.85 reference estimate. Native audit found six existing popups already match; update StorageFull/OutOfTime production prefabs and their builders from the existing convention profile. Match the runtime fallback Result Modal and Developer overlay too. Tutorial cutout masks and toast backgrounds retain their distinct non-popup roles.


## Final failure-transition and mask verification (2026-11-26)

Both failed-round returns now display the MainMenu's original illustrated loading art instead of black, retaining .11s press, .22s reveal, actual readiness and .28s dismissal. Timeout feedback matches full-storage feedback. All **8** production popup dim colors exactly equal MainMenu Settings **RGBA(0,0,0,.97)**; runtime Result fallback and Developer modal use the same value. Original MainMenu prefab and art remain unchanged. Guides/Toasts are distinct roles and retain their existing presentation.

Final combined boundary run passed 18/19 (`84b675975e1346dea77f5bac6335cc7f`); its new native progress assertion caught a slow first frame skipping the reveal endpoint and leaving 1%. Fade now commits 90% at reveal completion regardless of frame count. All four affected scenarios passed after repair (`1508e23f841d44cc89c48a1455e4b327`): real storage and timeout Home transitions, exception cleanup, and iPhone 11/12 mini/13 Pro Max/14 Pro native bounds/captures. Other focused purchase/Shop/reuse/shared-motion cases passed in the combined run and did not change after the endpoint repair. No full-project suite or physical device claim.

Native captures of timeout and illustrated loading on all four devices are saved; iPhone 14 Pro captures were visually inspected. Native readback confirms exact source-art references, matching mask colors and no modified scene/MainMenu prefab. Project validator passed with the existing MenuNavigationSystem ownership advisory, compilation/latest Console contained no errors, source/native whitespace checks passed, and fast Play options remain 1/1. Dependency lookups remain initialization-only. The transition is first-use Resources key `Prefabs/UI/FailureSceneTransition`; its transient Canvas/root is destroyed after navigation or recovery. No startup preload, new texture, gameplay rule, economy or save change. [Evidence](../Evidence/failure-return-transition/verification.json).
