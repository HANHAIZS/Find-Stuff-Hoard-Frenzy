---
id: startup-and-level-transition
title: Separate startup opening and level-entry loading artwork
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---
# Startup opening and level transition

## Goal
Use the supplied blue laundry illustration for MainMenu-to-level loading. Move the previous illustrated loading animation to application startup, before MainMenu.

## User-visible behavior
- Startup is the first enabled build scene. The original Background/Logo/progress presentation loads MainMenu automatically once per application launch; returning Home does not replay startup.
- MainMenu-to-level uses the supplied new background, retaining existing logo, progress bar, actual readiness, smooth 0.85-second sweep and 0.12-second full hold.
- Startup charges no energy. Level entry retains exactly-once charge/refund and guards. Return-home/replay are unchanged.
- Both backgrounds cover the screen without distortion at 720x1560 and 1080x1920. Startup and level transitions use unscaled time and prevent underlying interaction.

## Out of scope
Blender, video/audio creation, new SDK/network initialization, real download progress, save migration, gameplay/Shop changes and Foundation package edits.

## Ownership and architecture
Existing MenuNavigationSystem owns startup and level loading rules through project Commands and MenuModel's transient loading/progress. SceneLoadingGateway remains the Unity async adapter. New StartupView is scene-owned presentation; no persistent manager, second architecture or singleton. MainMenuView continues level transition presentation. Editor builder creates startup prefab/scene and updates first build entry via Unity APIs.

## State and persistence
Existing loading state and operation identity are reused. No save schema changes. Startup does not spend energy or change progression. Commands own state mutation; views cache dependencies in initialization and send Commands.

## UI, prefab, scene, and Inspector impact
- New Sprite Assets/Sprites/UI/MainMenu/Transition/LevelBackground.png copies /Users/zhangshuai/Downloads/dbug62eir58000800kd0@2x.png unchanged. Direct reference owned by MainMenuPage.
- Preserve original Transition/Background.png, also referenced by Team art; use it directly for new Assets/Prefabs/UI/StartupPage.prefab and Assets/Scenes/Startup.unity.
- Both screen domains have one root overlay Canvas and ordered Pages/Panels/Popups/Guides/Effects/Toasts/Blockers hosts; loading content lives under Blockers. No Popup/Stack change or gameplay pause.
- Startup scene owns loading display/subscriptions and releases held activation on destruction. Menu owner retains its established teardown path.
- Allowed existing prefab edits: Transition/Background Sprite and its aspect fitter ratio only. Existing logo, bar, input, Shop, wallet, settings and navigation authored fields are protected. Builder regeneration must retain the new entry artwork and Startup-first build order.
- No new Resources key or startup popup dependency. Exact Inspector readback replaces manual setup.

## Integrations and failure behavior
No network dependency. Missing/unavailable MainMenu or start/completion failure releases gate, shows an on-screen retry action, never charges energy and can retry. Operation identity rejects stale completion. Owner destruction releases held activation. Unity async loading is not cancellable; no user cancellation is added.

## Performance considerations
One supplied Sprite image, max imported dimension 2048, no mipmaps. Startup UI has scene lifetime; the original background texture remains shared with Team. No persistent UI or eager popup loading. Cache dependencies; no per-frame hierarchy search. Device memory/load profiling remains manual.

## Acceptance criteria
- [x] Original art/progress appears on launch and automatically reaches MainMenu without energy cost.
- [x] New art appears on actual menu-to-level entry with existing progress/hold and charge behavior.
- [x] Return Home does not replay startup; replay behavior remains intact.
- [x] Startup failure/retry, duplicate requests, stale callbacks and teardown covered.
- [x] Two portrait layouts/screenshots, exact asset hashes/refs and protected boundaries checked.
- [x] Convention, compile, EditMode and PlayMode results recorded, including known unrelated failures.

## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Startup/level policy | EditMode fake operation; real PlayMode scenes | 55/55 EditMode and 3/3 focused PlayMode passed |
| UI/resources | Unity exact readback, protected audit, screenshots | Both prefabs valid/0 issues; four portrait captures inspected; PNG matches original |
| Failure/lifecycle | Missing scene/load fail/retry/teardown | EditMode and actual Retry/teardown PlayMode checks passed |
| Regression | Project validator, Console, project test assemblies | 0 warnings, 0 Console errors; full PlayMode 36/38, known failures below |

## Definition of Done
- [x] Files and ownership match implementation.
- [x] Required behavior and failure cases have evidence.
- [x] Remaining device checks and suite failures reported.

## Decision log
- 2026-11-20: User supplied explicit artwork and reassignment. Retain the logo/bar in both presentations, create Startup as first build scene, and preserve the original image because Team also references it. Editor direct scene entry remains available for development; application startup is the build's first scene.

## Verified implementation and evidence (2026-11-20)
- Red-first job c888e9148c1742d68e95762e6ed96155: both startup tests failed on the missing StartGameCommand before production implementation. Earlier discovery runs selected zero tests and are not counted as evidence.
- EditMode job ee043690e3f54e75aacf5e0fa2f7f653: 55/55 passed, including StartupTransitionTests readiness/no-charge/duplicate guard and unavailable/start-failure/wrong-completion/stale-callback/retry/teardown coverage.
- Focused PlayMode job edac6dcc1e49450a86b5d458bd1532dd: 3/3 passed. RealStartupLoadsMenuWithoutChargeAndHomeDoesNotReplayIt exercises real Startup -> MainMenu -> Level01 -> MainMenu, a visible 100% hold, zero startup charge, one level-entry charge and no replayed opening on Home. DestroyingStartupReleasesRealHeldActivation verifies actual held async operation teardown. BothPresentationsFitPortraitAndStartupFailureCanRetry verifies on-screen failure and actual Retry pointer input, both background bindings, screen-cover bounds, logo/bar fit and blocker raycast at both portrait resolutions.
- Full project PlayMode job 76bb49dbeffa41919b0c942c69eb528a: 38 total, 36 passed, 2 failed, 0 skipped. The failures are ExtraStoragePlayModeTests.FifthLevelStillShowsTheExistingAdControls and ExtraStoragePlayModeTests.SixthLevelUnlocksEachExtraAndRestartRestoresTheButtons, both Locked Order raycast assertions with no hits. These same failures were recorded before this task in job 4113676aafe94d6ab897a5887451c4c5. Level05/Level06 code/scenes were not repaired or modified by this task. Full project PlayMode is not green.
- Final Unity Console query returned 0 error entries. Project validator passed with 0 warnings.
- Exact Unity readback: MainMenuPage and StartupPage both Valid=True, Issues=0, one Canvas each. MainMenu transition points to LevelBackground.png (aspect 0.7539063); Startup transition points to original Background.png (aspect 0.8193863). Both backgrounds preserve aspect and raycast. Startup is first enabled build scene, followed by MainMenu and the original seven level entries.
- New PNG is byte-identical to the user's original: 4490064 bytes. Imported Sprite texture is 1544x2048, max dimension 2048, no mipmaps. Original background is retained and still shared with Team. Startup scene/UI is destroyed after activation; no explicit global texture unload or persistent root is introduced.
- MainMenuPage exact serialization diff contains only the Transition/Background Sprite reference and its AspectRatioFitter ratio. MainMenu.unity and MainMenuBuilder.cs are byte-identical to backups. Old artwork, Shop/wallet/settings/navigation controls and original logo/bar layout remain unchanged.
- Evidence folder: /Users/zhangshuai/Documents/ChatGPT/Hunt/StartupTransitionUI. Four screenshots Startup-720x1560.png, Startup-1080x1920.png, LevelEntry-720x1560.png and LevelEntry-1080x1920.png were visually inspected. Folder also contains backups, per-file diffs, asset-audit.json and verification-results.json.
- Dependency review: StartupView resolves MenuModel only in Awake; StartGameCommand resolves the navigation System once per execution; navigation dependencies remain in OnInit. No per-frame hierarchy scanning or dependency lookup added.

## Changed boundary
- New runtime: Assets/Scripts/Game/Commands/Menu/StartGameCommand.cs and Assets/Scripts/Game/ViewControllers/Startup/StartupView.cs.
- Updated runtime: Assets/Scripts/Game/Systems/Menu/MenuNavigationSystem.cs extracts the existing common load path and adds startup without charging.
- New Editor tool: Assets/Scripts/Game/Editor/Menu/StartupTransitionBuilder.cs. Existing MainMenuTransitionBuilder.cs calls it so regeneration retains the split artwork and Startup-first build order.
- New assets: Assets/Prefabs/UI/StartupPage.prefab, Assets/Scenes/Startup.unity, Assets/Sprites/UI/MainMenu/Transition/LevelBackground.png and Unity-generated metadata. Startup has its own scene-local overlay Canvas/seven layer hosts, Main Camera, Directional Light and EventSystem.
- Updated assets: Assets/Prefabs/UI/MainMenuPage.prefab background/ref ratio only; ProjectSettings/EditorBuildSettings.asset adds Startup first. All authored Unity assets were created/edited through Unity Editor APIs, never by text replacement.
- New tests: Assets/Tests/EditMode/StartupTransitionTests.cs and Assets/Tests/PlayMode/StartupTransitionPlayModeTests.cs.
- Documentation: this spec, historical transition spec supersession and UI layer adoption.

## Remaining platform checks
Physical notched-device/touch rendering, application cold-launch timing and device memory/frame-time profiling remain unperformed. Editor verification proves scene routing and layout at the stated resolutions, not device performance. In the Editor, play the Startup scene to preview the full opening; entering MainMenu or a level directly continues to support development. Builds enter Startup automatically. No store/network/SDK readiness is implied by the startup progress.


## 2026-11-20 follow-up verification correction
The earlier 55/55 EditMode run preceded the Startup scene/build-settings authoring step. A later full run (809e13d1cc0e417e931902354627a322) exposed one stale assertion in MainMenuTests.MainMenuPrefabAndStartupSceneAreAuthored, which still expected MainMenu at build index 0. The authored Startup-first/MainMenu-second configuration is intended and passed real routing tests. The asset test now checks that configuration and the Startup prefab explicitly; a fresh complete EditMode rerun is recorded in menu-wallet-tab-visibility.md. This is a test expectation correction, with no additional runtime/build-settings changes.

## Editor restart at100percent —2026-11-26

Reproduced normal Startup Play stuck at100percent with an abandoned MenuNavigationSystem request retained across Play entries. Native readback showed Domain and Scene reload both disabled (enterPlayModeOptionsEnabled=true, DisableDomainReload|DisableSceneReload); the runtime gateway/provider/save store were production types, and the old request had SceneDone/CleanupStarted/Abandoned/OwnerReleased set while Startup was active. Restore standard Editor Play Mode reload through EditorSettings API; no gameplay, navigation, persistent-save or UI changes. Verification scope: real Startup entry plus existing focused startup flow regressions.

Final verification: StartupTransitionPlayModeTests.RealStartupLoadsMenuWithoutChargeAndHomeDoesNotReplayIt and DestroyingStartupReleasesRealHeldActivation completed successfully (job6f3db43e65064b6ab22f03fe8a252740). This covers real Startup→MainMenu→Level01→Home, energy charging and owner destruction. Additional native Startup reload reached MainMenu with request=null and an empty notice; no diagnostic warning was emitted. Intermediate ordinary editor entries reached MainMenu with a failure notice, so they are not counted as clean-start evidence. Native EditorSettings now explicitly disables the fast-entry override and clears both option bits (enabled0/options0); save occurs after Test Runner teardown because the runner restores its own settings snapshot. No runtime code, player save, scene/prefab or latest HUD layout changes. Physical-device verification is outside this Editor-only repair.

## Fast Editor startup with clean project session —2026-11-26

Measured ordinary full-reload Play entry: ExitingEditMode400196.849→EnteredPlayMode400242.310 (45.461s), Startup400242.867→MainMenu ready400245.948 (3.081s). Optimize Editor entry by disabling only Domain Reload, retaining Scene Reload. Project architecture resets at SubsystemRegistration and detaches old navigation operation/render callbacks and content leases without model publication or save writes. Reset the Editor-only registration patch so prior test overrides cannot leak. No Foundation/QFramework source changes, player-load shortcut, hidden loading bar or reduced readiness checks. Verify fresh architecture/loading after reset, repeated native Play timings, and existing real startup/level-entry/recovery tests. The earlier full-reload setting is superseded only with this explicit session reset.

Final evidence: Docs/Evidence/startup-fast-play/timings.json. Native ordinary Play from Startup to usable MainMenu took2.141s and1.629s after independently saving enabled1/options1; no domain reinitialization occurred in those runs. Full-reload baseline was49.099s to usable menu. First Play after a code compilation still requires compilation/reload and is not represented by the fast-repeat measurements. The temporary Editor probe and its meta are removed. Startup EditMode tests passed3/3 including stale-session reset (job9c0f91bef1b64776abfd773a84aaf160); final real Startup→Home→Level01→Home and owner-release PlayMode tests passed2/2 (jobe7c6be4a2a5e4d9da023a76465f00caa). Foundation validator passed with the existing MenuNavigationSystem ownership warning; no new compiler errors. EditorSettings saved again after Test Runner teardown. This optimization is Editor-only; player cold-start timings remain unmeasured.
