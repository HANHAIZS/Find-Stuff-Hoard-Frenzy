---
id: main-menu-settings
title: Main menu settings popup and wallet overlap
status: Verified
owner: Project
created: 2026-11-18
updated: 2026-11-18
---
# Main menu settings popup and wallet overlap

## Goal
Adjust coin/energy overlap and create the supplied settings interface faithfully in the existing Unity main menu.

## User-visible behavior
- Move both wallet icons right by ten design units; move plus badges from (-36,-32) to (-38,-24), overlapping icons more. Shift/narrow balance labels so digits remain unobstructed.
- Add the supplied gear at the top-right of the safe area. It opens a centered modal matching reference13, with title Setting and close X at the top-right of the panel.
- The upper inset contains Music, Sound, Haptics left-to-right with their correctly matched sprites and white MikadoBlack captions.
- Below inset: green Contact us button with supplied chat icon at left, then cyan Restore Purchases. Both remain visually clickable placeholders with no external action.
- Three preference toggles default on, show a rounded red diagonal slash when off (green icon retained) and persist independently. Current project has no audio/haptic playback module or audio clips; this task wires preference state, not new music/sound/vibration content.
- Close X/Back closes the popup. Other main-menu buttons, wallet changes and scene entry are blocked while it is open; passive energy recovery continues.

## Out of scope
Contact/email/network, IAP/restore SDK, new audio/vibration content, avatar, gameplay settings popup and unrelated menu/level changes.

## Ownership and architecture
| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| Persistent preferences | Model | Models/Settings/UserSettingsModel, UserSettingsData | Three booleans |
| Changes and save | Commands/System | Commands/Settings; Systems/Settings/UserSettingsSystem | Existing architecture only |
| Storage | Utility | Utilities/Settings/UserSettingsRepository | Independent v1 slot, existing Foundation Save |
| Menu modal state | Model/Command | MenuModel.SettingsOpen; SetSettingsOpenCommand | Gate composition with Loading |
| Popup lifecycle | ViewController | MainMenuView.Settings partial; SettingsPopupView | Load once, cache, reuse, cleanup |
| Navigation | Foundation utility | UiPopupRouter, Replace | No Stack/Queue added by project |
| Authoring | Editor | Editor/Menu/MainMenuSettingsBuilder | Unity APIs, preserve other properties |

## State and persistence
Slot clutter-hunt-settings v1, music/sound/haptics booleans, all true for a missing save. Existing wallet/progress slots unchanged. Preserve unrecoverable/newer saves and allow session preferences with notice. Reuse validated backup even if repairing primary fails, and retry repair without replacing a valid backup with a corrupt primary. Save on toggle and retry close/pause. No state writes directly from a ViewController.

## UI, prefab, scene, and Inspector impact
Settings gear is a direct sprite reference under Assets/Sprites/UI/MainMenu/Settings. Popup images use the same Sprite directory and are referenced only by a new Assets/Resources/Prefabs/UI/Popups/SettingsPopup.prefab, Resources key Prefabs/UI/Popups/SettingsPopup. Menu has a configurable key and Popups host reference, no hard startup popup prefab reference. First open loads/instantiates/initializes once, close hides for reuse, menu destruction unregisters/destroys its popup and releases model subscriptions. Missing resources/bad component/init failure preserve the current page and gate and allow retry.

Root popup has DimBackground and PopupContent, no independent Canvas/sorting. It mounts under existing Content/Layers/Popups. MainMenuView owns the loading/modal composed Pages gate and disables popup input under Blockers. Effects/Toasts remain noninteractive. Popup outside dim blocks input; only explicit X/Back closes. No new gameplay pause/Time.timeScale policy. Only new gear/popup and requested wallet overlap/title fitting are modified; nav animation, white border, fonts and existing scene references preserved.

## Integrations and failure behavior
No external actions, SDKs or network. Existing QFramework initialization owns dependencies; all cached at initialize. Stale hidden popup callbacks cannot toggle state. A destroyed owner cannot publish a popup. Resource failure never sets SettingsOpen or leaves a blank blocker. Settings read/write errors use existing Toasts.

## Performance considerations
Only the small gear is referenced at startup. Popup art stays behind first-use Resources loading, instances/subscriptions reused; no per-frame hierarchy scans or repeated dependency lookups. Popup resize fitting checks cached viewport/safe area. No global resource unload on close.

## Acceptance criteria
- [x] Gear, wallet overlap, exact text and Music/Sound/Haptics order match references.
- [x] First-use load, same-instance reopen, close/back and owner teardown pass actual runtime checks.
- [x] Modal blocks navigation, wallet increments and level entry; loading gate remains authoritative.
- [x] Toggles persist; Contact/Restore placeholders do not alter state or launch external actions.
- [x] Missing-key failure preserves menu input, retry works and no orphan instance remains.
- [x] Screenshots at 720×1560 and 1080×1920 inspected; fonts/captions fit.
- [x] Existing tests, prefab/project validation and compilation pass.

## Verification matrix
| Boundary | Evidence required | Result |
| --- | --- | --- |
| Preferences | Defaults, toggle/save, independent slots, failure recovery | Passed: 48 EditMode tests |
| Popup | Actual resources load, raycasts, input gates, reuse/failure/cleanup | Passed: 19 PlayMode tests |
| Layout | Two portrait viewports, screenshot, exact asset refs | Passed: both viewports and final 96×14 OFF capture |
| Project | Compile, convention and prefab validators, existing suites | Passed: live compilation, 0 console errors, both prefabs valid, 0 convention warnings |

## Definition of Done
- [x] Architecture, paths, lifecycle and gates match final implementation.
- [x] Confirmed acceptance criteria pass with fresh evidence.
- [x] Guarded installation and recoverable backup complete.
- [x] Remaining real-device/audio integration checks reported.

## Off-state refinement
The user supplied an OFF reference: retain the green icon with a left-bottom to right-top red slash. A native SettingsOffSlash Graphic draws the shaded rounded bar; it is noninteractive and explicitly requires CanvasRenderer. Initial screenshot checks caught missing rendering despite an active object; rendered-pixel coverage, not only state flags, now verifies visible red. Contact/Restore button rect heights account for their transparent margins, and longer labels use larger MikadoBlack matching the reference.

## Verification evidence

- First regression failed before SettingsPopupView existed. Preference defaults, save round-trip, future/corrupt save protection and gate rules: 48 EditMode tests passed.
- Runtime tests cover Resources first use, same-instance reopen, close, teardown/router cleanup, hidden callback rejection, actual raycast interception, missing-key failure/retry and modal/loading gate composition.
- Screenshot-based red-pixel check first exposed a missing CanvasRenderer on the native red-slash Graphic; after explicitly requiring that component and rebuilding, both portrait OFF captures render the shaded red bar and pass pixel coverage. Its mesh has 105 vertices, alpha1 and UI/Default material; triangle winding was not the cause.
- On/off screenshots inspected at 720×1560 and 1080×1920. Music/Sound/Haptics order, caption positions, wallet overlap and increased Contact/Restore label sizes match the requested references.
- Current project contains AudioListeners but no music/sound AudioSources, clips or vibration module. This feature saves the three preferences and their UI states; it does not claim audible or physical feedback playback integration.

## OFF size refinement
User review requested a smaller slash. Length changed from 130 to 96 and thickness from 22 to 14 on the unchanged 112×112 icon. Including the small shadow, both ends remain within the circular cream border; 45 degree direction and green icon are unchanged.

## Installed verification (2026-11-18)
- Guarded installation: 65 files, byte-for-byte comparison with the tested clone. Recoverable pre-install zip: `/Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-设置弹窗接入前备份.zip`. OFF-size refinement backed up separately in `SettingsUI/红色斜杠缩小前备份.zip`.
- Final behavioral suites: 48/48 EditMode and 19/19 PlayMode; final visual refinement reran the existing capture test, 1/1 passed for both 720×1560 and 1080×1920.
- Live Unity AssetDatabase readback confirms all three slash sizes 96×14 with CanvasRenderer, correct left-to-right order, MikadoBlack text, exact button captions, wallet offsets and first-use resource key. MainMenuPage has no hard popup/art dependency; both Foundation prefab validators report Valid=True, Issues=0.
- Live editor finished compilation without errors; project convention validation passed with 0 warnings. No scene rebuild or real save mutation was used for validation.
- Remaining scope: real device visual/safe-area checks and future audio/haptic playback integration. Contact us and Restore Purchases intentionally have no external action.

## Wallet icon vertical refinement
User requested both wallet icons slightly higher to match the latest reference. Coin and energy icon anchored positions change from (-54,0) to (-54,6), preserving amount-panel and plus-badge positions. Both authoring builders retain this value on rebuild.

Wallet vertical adjustment verified: existing portrait-layout capture passed (1/1, both viewports). Live prefab readback confirms coin/energy (-54,6), plus (-38,-24) and amount panel (20,0); MainMenuPage validator Valid=True/Issues=0, console errors=0, project convention warnings=0. Visual change adds no runtime work. Backup: `SettingsUI/金币体力图标上移前备份.zip`.
