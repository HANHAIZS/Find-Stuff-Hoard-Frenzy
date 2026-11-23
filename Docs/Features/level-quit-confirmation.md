---
id: level-quit-confirmation
title: In-level quit confirmation
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---
# In-level quit confirmation

## Goal

Clicking the red Exit icon in the existing in-level settings rail opens the supplied Are You Sure? confirmation above the unchanged round.

## User-visible behavior

- All seven levels share the red Exit trigger; the gear still opens settings.
- Replace the rail with the centered blue/gold popup, supplied title bar and close art, white outlined Are You Sure?, You will lose :, cream inset with crying character left and broken heart right, and red/gold Quit button.
- Close or Back/Escape hides the confirmation and resumes the exact round, stash and camera position. Outside taps are blocked and do not confirm.
- Quit returns to MainMenu Home once. Entry already spends energy; quitting neither charges nor refunds energy and does not grant progress.

## Out of scope

Payments, Shop, other menu visuals, energy economy changes, new pause/time policy, Foundation package changes, Blender and new artwork generation.

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| State mutation | Command | Commands/Menu/LevelQuitCommands.cs | SetLevelQuitOpenCommand, ConfirmLevelQuitCommand |
| Transient state | Model | Models/Menu/MenuModel.cs | LevelQuitOpen, no save migration |
| Navigation rules | System | Systems/Menu/MenuNavigationSystem.cs | Guarded free return; failure preserves confirmation for retry |
| Unity presentation | ViewController | ViewControllers/Levels/FirstLevelView.Quit.cs, LevelQuitPopupView.cs | Shared scene owner, cached dependencies |
| Authoring | Editor | Editor/Menu/LevelQuitPopupBuilder.cs | Native prefab authoring and surgical rail Exit Button binding |
| Reusable infrastructure | Foundation | Existing UiPopupRouter | Consume Replace; do not modify packages |

## State and persistence

Only project Commands mutate LevelQuitOpen. Prepare and validate the resource before setting the quit gate; set it before replacing settings so the page gate cannot briefly release. Normal scene/tab/wallet/settings/purchase entry rejects LevelQuitOpen. Confirm requires a playing-level scene and its own gate; loading prevents duplicate actions. No change to save data, collection state, preferences or wallet. Passive recovery remains existing policy.

## UI, prefab, scene, and Inspector impact

- New Assets/Resources/Prefabs/UI/Popups/LevelQuitPopup.prefab, key Prefabs/UI/Popups/LevelQuitPopup; root inactive, CanvasGroup, DimBackground + PopupContent, no new Canvas.
- New Sprite files under Assets/Sprites/UI/LevelQuit: Character.png, Heart.png, Inset.png, QuitButton.png. Copy source bytes unchanged. Background, TitleBar, Close reuse exact existing MainMenu/Settings Sprites (SHA256 confirmed identical to supplied artwork). MikadoBlack existing font.
- FirstLevelView owns first-use load, initialization, router registration, same-instance cache and teardown. Serialized key configurable; no startup hard reference/preload. Missing host/resource/component/binding gives existing Toast, destroys failed instance and preserves rail and input state; retry supported.
- Existing Safe Area/Layers/Popups host with UiPopupRouter Replace; no stack. PortraitScale owns full-screen dim coverage and safe centered content in the level's scaled UI domain. Pages/HUD/Panels gates compose result, settings, quit and Loading; keyboard goes through guarded cancel. Popups cannot bypass loading.
- Settings prefab changes only PopupContent/Exit Button and its serialized binding. Preserve other transforms, sprites, aspect settings and authored values. Existing scene components remain stable, with a focused FirstLevelView partial.
- Result replacement, owner disable/destruction and scene exit close/unregister owned popup and release only their state. No global unload.
- Inspector confirmation performed through exact prefab readback and PlayMode.

## Integrations and failure behavior

No SDK/network/content-update dependency. Invalid target/load exceptions keep confirmation usable, do not spend/refund, and allow retry. Loading and stale inactive listeners reject input. No timeScale mutation.

## Performance considerations

One first-use Resources lookup and prefab instance; subsequent opens reuse it. Dependencies cached during initialization. Layout updates only on viewport/safe-area changes. No new per-frame scans/subscriptions to gameplay state.

## Acceptance criteria

- [x] Red Exit opens supplied confirmation; cancel preserves round and releases input.
- [x] Quit returns Home once without energy/progress mutation.
- [x] Resource failure/retry, stale actions, loading composition and teardown work.
- [x] Prefab references match supplied artwork; 720x1560 and 1080x1920 layouts remain visible.
- [x] No startup popup instance; reopen reuses it; all seven levels use shared integration.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Conventions | project Python validator | Passed with 0 warnings on 2026-11-20 |
| Compilation | Unity console | 0 compiler/runtime errors after full regression |
| Commands | guarded confirm, failure and retry tests | SceneTransitionTests passed: own gate required, duplicate rejection, missing target, synchronous/asynchronous failure and retry; energy unchanged |
| Runtime | real pointer, cancel, reuse, cleanup, actual Home routing | Settings integration, cancel/free Home return, missing/wrong resource and host, loading composition, cache and teardown passed. All seven level scenes opened and cancelled confirmation. |
| Assets/layout | exact readback, hashes and dual portrait screenshots | Popup validator Valid=True, Issues=0; all supplied PNG hashes matched; 720x1560 and 1080x1920 captures visually inspected. Old gameplay hint dismissed on successful open. |
| Full regression | EditMode and PlayMode suites; report known baseline failures | EditMode 58/58, job 38811172401d478aaa6e4bdfe497cde2. PlayMode 40/42, job b92e496ec118455fa8fbfc57452de8a8; only two existing ExtraStorage failures below remain. |
| Performance | cached lookups and instance/subscription review | Dependencies cached during initialization/command setup; one cached popup per scene owner, no new Canvas; layout only on viewport/safe-area changes. No device profiling claim. |

## Definition of Done

- [x] Ownership matches project QFramework roles.
- [x] Acceptance criteria verified with evidence.
- [x] UI authoring, Resources lifecycle and failure paths verified.
- [x] Validator/compile pass and tests reported honestly.
- [x] Status Verified only once evidence exists; device checks reported.

## Decision log

- 2026-11-20: Use existing settings rail red icon as sole trigger; supplied latest title bar hashes match existing art. Confirm is a dedicated guarded project navigation command. Keep current entry charge; no new quit energy mutation.

## Installed changes and evidence

- New runtime files: Assets/Scripts/Game/Commands/Menu/LevelQuitCommands.cs; Assets/Scripts/Game/ViewControllers/Levels/FirstLevelView.Quit.cs; Assets/Scripts/Game/ViewControllers/Levels/LevelQuitPopupView.cs.
- New native authoring tool: Assets/Scripts/Game/Editor/Menu/LevelQuitPopupBuilder.cs. Existing LevelSettingsBuilder binds the new Exit Button when authoring.
- Related edits: MenuModel, MenuNavigationSystem, WalletSystem, UserSettingsSystem, SelectMenuTabCommand, SetShopPurchaseOpenCommand, SettingsCommands, FirstLevelView.cs, FirstLevelView.Settings.cs and PortraitScale.
- Installed prefab: Assets/Resources/Prefabs/UI/Popups/LevelQuitPopup.prefab. Existing LevelSettingsPopup changed only by adding the Exit Button and its serialized binding; existing transforms, Sprite references and aspect settings preserved. No scene asset changes required.
- Tests: Assets/Tests/EditMode/SceneTransitionTests.cs; Assets/Tests/PlayMode/MainMenuPlayModeTests.cs; Assets/Tests/PlayMode/LevelQuitPopupPlayModeTests.cs.
- Captures: /Users/zhangshuai/Documents/ChatGPT/Hunt/LevelQuitPopupUI/Quit-720x1560.png and Quit-1080x1920.png. Test jobs and exact prefab readback: verification.json in the same directory. Recoverable pre-edit backups: backup/ in that directory.
- MainMenuPage.prefab remains byte-identical: ccd350bcd1a6e1918f1f9c0714a4c9ad4dcf944edca07c1fb7fd717ba582bc9a.
- Red-first evidence: job 29706d7e0a2c427e9c11b97129e6c9ca failed because the red Exit lacked a Button. Focused runtime job f5a5c69c688440989d5f3c6bab5b5bea passed 2/2; resource/all-level/portrait job 4d1878ce3bc54c518c0cb1a9065aad6b passed 3/3.
- Self-review confirmed cached initialization lookups, Command-owned transient state, composed input gates, no new startup reference, no new Canvas, failure-before-state-change ordering and native-only prefab edits.

## Existing failures and manual limits

- ExtraStoragePlayModeTests.FifthLevelStillShowsTheExistingAdControls and ExtraStoragePlayModeTests.SixthLevelUnlocksEachExtraAndRestartRestoresTheButtons still fail at ExtraStoragePlayModeTests.cs:86 because the Locked Order raycast is empty. These match the baseline failures recorded before this feature (37/39); neither test nor its target controls was changed here.
- Physical Escape/Android Back and device cutout safe areas remain manual checks. The guarded cancel handler, loading rejection, desktop portrait layouts, real UI pointer path and scene cleanup are automated; this is not device input or profiling evidence.
- No Blender MCP used. No save schema, Foundation package, payment or economy policy changes.
- 2026-11-20: Dismiss the already-visible gameplay hint on successful popup open so it cannot obscure the supplied title; failure Toasts remain available.
