---
id: menu-scene-transition
title: Main menu to game loading transition
status: Verified
owner: Project
created: 2026-11-18
updated: 2026-11-18
---
# Main menu to game loading transition

## Goal
Replace the existing main-menu loading shield with the supplied full-screen illustration, upper-center FIND STUFF logo and lower-center smooth progress bar matching the supplied layout.

## User-visible behavior
- Only MainMenu to a game scene uses this artwork; existing return-home, replay and next-level behavior remains available.
- Background fills the screen with aspect-preserving cover crop. Logo is horizontally centered, around 21.5% from the top. Bar spans about 80% of viewport width, centered near 8.5% from the bottom, with percentage in white MikadoBlack.
- Progress moves monotonically and smoothly, driven by the actual Unity async operation. Scene activation waits for readiness, a roughly 0.85-second minimum visual sweep and a 0.12-second full-bar hold. No premature 100% while scene loading is incomplete. Timing uses unscaled time.
- The full-screen Blockers layer intercepts all page/settings/wallet/keyboard actions throughout entry. Repeated requests do not charge energy again.
- Normal entry still charges exactly one energy. Preflight failure does not charge; load-start or completion failure refunds once, clears transition/gate and uses the existing notice. Retry remains available.

## Out of scope
New game content, intro movie, audio, background regeneration, download/hot update, return-home/replay transition artwork, SDKs, save migrations and additional navigation controls.

## Ownership and architecture
| Responsibility | Owner | Type/path |
| --- | --- | --- |
| Navigation and progress mutation | Commands/System | Commands/Menu/SceneTransitionCommands; existing MenuNavigationSystem |
| Runtime observable state | Model | MenuModel TransitionVisible and LoadingProgress |
| Unity async adapter | Utility | Utilities/Scenes/SceneLoadingGateway and operation contract |
| Rendering and layout | ViewController | MainMenuView.Loading partial, cached references |
| Prefab authoring | Editor | Editor/Menu/MainMenuTransitionBuilder |
Foundation packages are unchanged. All dependencies register in ClutterHuntApp.Init and cache during initialization.

## State and persistence
Transient progress, current async operation and gate only; no save schema changes. Existing wallet spend/refund/save owners remain unchanged. UI callbacks send Commands and bind Model values. Direct scene calls remain behind a testable project-owned adapter.

## UI, prefab, scene, and Inspector impact
- MainMenuPage owns a new direct-reference Transition child under Content/Layers/Blockers, without a new Canvas or sorting override. It is hidden while idle; existing shield remains fallback for other loading states.
- Supplied PNGs are copied unchanged as Sprite assets to Assets/Sprites/UI/MainMenu/Transition/{Background,Logo,ProgressFrame,ProgressFill}.png. Direct references are owned by Assets/Prefabs/UI/MainMenuPage.prefab; startup residency is accepted for this small entry screen, without duplicate Resources assets or loaders.
- Scene file, level art, original settings popup, wallet/nav geometry and existing authored controls are protected. Only new transition fields/hierarchy and loading rendering may change. Existing builders call the focused transition builder so explicit menu regeneration retains the screen.
- Input and lifetime owner is MainMenuView plus existing MenuNavigationSystem Loading flag. No modal stack changes; this is a Blocker, not a Popup. Main-menu destruction releases any held Unity activation to prevent a stuck pending operation; normal scene activation destroys the scene-local UI and subscriptions.
- Unity AsyncOperation has no cancellation API; user cancellation is not added. No network dependency. If the owner is unexpectedly destroyed while loading, release held activation and let the existing completion path resolve/refund, without retaining Unity view references.

## Integrations and failure behavior
Preflight checks availability before charging. Synchronous load failure or wrong completed scene refunds once and resets progress visibility/gate. Stale completion callbacks are ignored by operation identity. A failed attempt can retry. Progress does not pretend a stalled operation is complete; loading uses Unity readiness. Zero energy and settings-open requests continue to reject before starting.

## Performance considerations
Direct art references are loaded with the menu. Four additional Sprite images, no per-frame scene/hierarchy searches; View/System dependencies cache at initialization, Commands resolve at execution setup; updates run only during transition and layout only on viewport/safe-area changes. Rounded fill caps use a sliced source Sprite and width adjustment, avoiding per-frame textures/meshes.

## Acceptance criteria
- [x] Visual layout matches the reference at 720×1560 and 1080×1920; original art hashes preserved, MikadoBlack percentage, rounded progress fill inside frame.
- [x] Real menu-to-level entry displays advancing progress, visible 100%, then activates the game without duplicate charge or lingering blocker.
- [x] Loading blocks all lower-layer menu/wallet/settings actions, including repeated commands.
- [x] Preflight/load failures and retry release the gate and preserve/refund energy correctly; stale completions do not affect a later request.
- [x] Return-home/replay behavior and existing focused tests remain passing.
- [x] Project convention, prefab validation, fresh compilation and exact runtime/asset readback pass.

## Verification matrix
| Boundary | Evidence required | Result |
| --- | --- | --- |
| Commands/System | Fake-operation readiness, progress, failures/refund, repeated and stale calls | Passed: 53/53 EditMode suite |
| Runtime | Real pointer entry and activation, blocked input, cleanup | Passed: 22/22 PlayMode suite, including real activation/100% hold and actual owner destruction |
| Visual | Two viewports, partial/full progress captures and asset readback | Passed: 720×1560,1080×1920 and actual 100% entry capture; live references read back |
| Regression | Existing EditMode and PlayMode tests | Passed within the 75-test final suites |
| Project | Convention checker, Unity compile and prefab validator | Passed: live compilation, 0 errors,0 convention warnings, prefab valid/0 issues |

## Definition of Done
- [x] Ownership, resource paths and lifecycle match final code.
- [x] Acceptance and failure criteria have evidence.
- [x] Tests and exact screenshot/asset checks pass.
- [x] Guarded installation and recoverable backup complete.
- [x] Device limitations reported and status set Verified only after evidence.

## Verification evidence
- Regression first failed because the original menu had no full-screen Transition child.
- Initial full suites: 53/53 EditMode and 21/21 PlayMode passed, including five readiness/failure/idempotence tests and real entry. Both 720×1560 and1080×1920 partial/full loading captures inspected. Four supplied PNGs are byte-identical.
- Existing prefab-block audit permits only MainMenuView serialized transition references and the Blockers child list; other original authored blocks remain unchanged.
- Independent read-only review found no concrete functional defect. Additional real 100% frame/hold and owner-destruction checks added before final installation.

## Final installed evidence
- Final suites: `transition-edit.xml` 53/53 and `transition-play-verified.xml` 22/22 passed. New real-load tests observe 100% before activation and >=0.10-second visible full interval, save a nonblank actual-rendered 100% screenshot, and destroy MainMenuView during a real held load to prove release. Screenshot tests prepare GameView and await asynchronous PNG writes.
- Both supplied portrait layouts and partial/full bar captures inspected. Original PNG bytes preserved, sliced fill retains rounded end caps at partial/full widths and stays inside frame. Native GIF preview uses the captured UI frames.
- Independent read-only review found no concrete functional defects; its two test gaps were closed by the final real-load tests.
- Installation: 32 files, all byte-identical to the tested clone. Backup: `/Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-过场动画接入前备份.zip`. Existing serialized prefab blocks changed only for the new controller bindings and Blockers child list.
- Live Unity compiles with 0 console errors. Project validator passes with 0 warnings. MainMenuPage validator Valid=True/Issues=0. AssetDatabase confirms one Canvas, hidden Transition under Blockers, all six controller refs, four correct Sprite paths, MikadoBlack percentage, sliced fill border29, background-only raycast and unchanged wallet icon positions(-54,6). No hard settings-popup dependency introduced.
- Resource/performance scope: four directly referenced Sprites load with the menu; no per-frame hierarchy search or new persistent root. The transition-only Command resolves its cached System at execution setup; view/System dependencies cache once. Bar/text redraw work is limited to the short loading interval. No scene file, save schema, level art or Foundation package changed.
- No remaining Inspector setup. Editor verification covers the two portrait resolutions; physical notched-device safe areas and device-specific load/render performance remain device checks, not claimed from Editor evidence.


## 2026-11-20 startup and level-entry split

Current behavior is specified in [startup-and-level-transition.md](startup-and-level-transition.md). The original illustrated loading presentation now runs in Startup before MainMenu, without energy cost. MainMenu-to-level retains the logo, progress and readiness/charge policy but references the newly supplied blue laundry background. Startup is the first enabled build scene; returning Home does not replay it. The evidence above remains historical for the original transition feature. Current test results, scope audit and device limitations are in the new spec.
