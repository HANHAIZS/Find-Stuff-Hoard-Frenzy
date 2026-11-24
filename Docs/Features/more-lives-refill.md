---
id: more-lives-refill
title: More Lives popup and wallet plus navigation
status: Verified
owner: Project
created: 2026-11-24
updated: 2026-11-24
---

# More Lives purchase

## Goal

Replace free wallet plus actions with Shop navigation and a supplied-art energy refill popup.

## User-visible behavior

Coins plus opens the existing Shop page without granting coins. Energy plus is hidden at 5/FULL and visible below 5; when visible it opens More Lives at the current remaining energy. Refill costs 900 coins and fills energy to 5/FULL; insufficient coins closes the modal and opens Shop without an insufficient-coins toast. Purchase success closes the modal without auto-starting a level. At full energy, show FULL and disable Refill without charging. Closing returns to the source page/round.

Replace the presentation and purchase rule in the existing zero-energy popup too; zero-energy Play/replay/Continue still opens the same lazily loaded popup. Preserve its existing auto-dismiss after natural recovery from zero. The manually opened energy-plus popup remains open while its count/timer refresh. Countdown reads the same absolute deadline/WalletSystem as HOME and shows FULL at 5. Natural recovery remains one per 15 minutes.

## Ownership and architecture

MainMenuView wallet callbacks send SelectMenuTabCommand or request the existing EnergyShortagePopupHost. SetEnergyShortageOpenCommand supports explicit manual opening at nonzero energy; default zero-energy guards remain. BuyEnergyCommand delegates to WalletSystem, which owns 900-to-full, full/insufficient/loading/modal/reentrant guards and joint wallet persistence. Existing pending-save/retry policy and wallet schema/key remain; no new persisted fields. EnergyShortageOpen remains the shared transient modal gate. Developer panel balance tools remain independent.

EnergyShortagePopupView caches wallet/system, displays dynamic count/timer and sends commands; host owns callbacks, gates and lazy cache. After animated close releases its own gate, its owner opens Shop via SelectMenuTabCommand (menu) or OpenGameSceneCommand(0, Shop) (gameplay). Owner disable/destruction cancels stale shop callbacks. Missing resources/bindings retain source page/input and allow retry.

## Art, UI and authoring

Keep Prefabs/UI/Popups/EnergyShortagePopup at Assets/Resources/Prefabs/UI/Popups/EnergyShortagePopup.prefab, preserving component GUID and owner keys. Revise only its requested hierarchy/bindings and matching Editor builder through Unity APIs. Popups/Replace within the existing MainMenu/Gameplay hosts, no new Canvas/sorting, full-screen translucent dim and safe centered fit. First-use loading, reuse and owner teardown remain. Background/title/inset/close/heart/button/coin match supplied PNGs byte-for-byte and already exist under Assets/Sprites/UI; reference them directly. The newly supplied clock/timer files differ from old assets and will be imported under Assets/Sprites/UI/MoreLives without replacing existing references elsewhere. All nine supplied images are direct prefab references. No generated art, Foundation or Blender work.

Layout: More Lives header and upper-right close; cream inset in upper-middle with large heart/current count/white plus at lower right; Time to next life: and clock/real timer below; wide green lower button with Refill, coin and 900 left-to-right. MikadoBlack throughout. FULL timer and disabled purchase at maximum. Popup safe-area layout is checked at 720×1560 and 1080×1920; existing production navigation geometry remains.

## Failure and lifecycle

Reject stale/double/competing modal/loading actions. No charge at full or below 900. Preserve joint pending wallet persistence and no repeated charge on retry. Escape/close/recovery/owner destruction release own gate. No network/SDK or automatic reentry after refill. Noninteractive art/text never blocks controls. No startup preload, per-frame searches or dependency lookups; one-second wallet refresh, cached bindings/subscriptions.

## Acceptance criteria

- [x] Coin plus navigates Shop with unchanged coins; energy plus opens current count and synchronized timer.
- [x] Any energy 0–4 refills to 5 for exactly 900 once; full never charges; insufficient coins opens Shop without changing wallet or showing insufficient toast.
- [x] More Lives matches supplied art/reference layout, Refill/coin/900, count/plus, clock/timer and MikadoBlack.
- [x] Zero-entry, natural recovery, cancellation, reopening, competing gates, owner cleanup and missing-resource retry work.
- [x] Native prefab readback, focused domain/runtime tests, screenshots, compile and project validator pass.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Wallet rules/save | Full EditMode, deterministic clock/save failure/reentry tests | 125/125 passed; WalletTests 19/19 |
| Runtime flow | MainMenu, energy/countdown, victory real-pointer tests | 31/31 then final 22/22 passed |
| Prefab/source art | Native six-binding/font/Sprite readback, nine source hashes | Valid=True/Issues=0; all PNG matches identical |
| Layout/input | Menu/gameplay captures at 720×1560 and 1080×1920 | Inspected; safe bounds and pointer hit tests pass |
| Compile/conventions | Unity console and Python validator | No new project errors; existing Request warning only |
| Review/performance | Independent read-only review and cached-update lifecycle inspection | No new blocker; hardware/profiler checks not performed |

## Out of scope

Shop product/pricing/IAP changes, new energy capacity or recovery intervals, changes to developer tools, automatic level entry, unrelated navigation/art/assets and Foundation package edits.


## Definition of Done

- [x] Acceptance criteria, runtime and authored UI verified.
- [x] Convention/compile/focused tests pass and evidence is recorded.
- [x] No source asset or unrelated prefab edits; hardware/profiling limits reported.


## Verification evidence — 2026-11-24

- Rule RED observed: 7/19 WalletTests failed against the old rule/API (job 56f4845e61a541b8a50768682de54fc5), including one-point instead of full refill and missing partial-energy manual entry. GREEN 19/19 (06738a583dcf4aa1ba20938d8d859a0c) verifies exact cost, partial/full guards, duplicate/reentrant observers, save retry and existing offline/legacy recovery. Full EditMode 125/125 then passed (3ad830da94cf499987241729a23d502e).
- Runtime: 31/31 passed across MainMenuPlayModeTests, EnergyShortagePopupPlayModeTests and EnergyCountdownPlayModeTests (ff88dca06afa439ba12f090f450a14d9). Final energy/countdown/victory set 22/22 passed after the last layout refinement (9b1611a36f80480eb6fa052cacd5d85e). This covers coin-plus Shop with no grant, live partial count/timer, refill/full/no duplicate cost, insufficient coins from menu and gameplay going Shop, cancel/result restoration, natural recovery in both modes, owner-disable cancellation, lazy reuse, missing/wrong resource/host recovery and victory Continue behavior.
- First runtime set exposed an old Not enough energy notice surviving after the now-handled modal. Successful modal opening now clears that stale notice through its Command. No insufficient-coins toast is created. An old screenshot wait also returned early on an existing file; portrait capture now awaits opening motion and a fresh capture file.
- Native Editor readback: all six component bindings valid, all seven text labels use MikadoBlack; nine Sprite references resolve to exactly the supplied art; zero child Canvases. UiPrefabValidator: Valid=True/Issues=0. Only EnergyShortagePopup.prefab was changed; its root/component identity and Resources key remain, seven existing sprites are reused without edits. New clock/slot hashes match the source PNGs. See [source audit](../Evidence/more-lives-refill/art-source-audit.json).
- Inspected final screenshots at [720×1560](../Evidence/more-lives-refill/MoreLives-720x1560.png) and [1080×1920](../Evidence/more-lives-refill/MoreLives-1080x1920.png); safe content/close/buy bounds, full-screen dim, real-pointer controls, visible labels and original source artwork verified in both menu and gameplay. Cream inset moved into the upper half and decorative rays contained inside it. No unrelated main-menu/navigation prefab geometry changed.
- Project validator passed with the existing MenuNavigationSystem.Request ownership warning; C# source diff check passed and no new Unity compiler/project errors were found. The known Unity Test Framework 1.1.33 BackgroundWatcher null exception on Play Mode exit (PlaymodeLauncher.cs:113) remains unrelated to project code.
- Read-only independent review found no new blocking defect. QA used MemorySaveStore and a deterministic clock, preserving actual-user balances. No new save schema, Foundation code, Canvas, generated artwork or Blender changes. Cached dependencies, one lazy instance/energy subscription, one-second updates and viewport-change-only fitting keep work bounded. No physical-device sweep, Player build or profiler measurement was performed.


## Full energy plus visibility (2026-11-24)

Hide only the HOME energy-add badge at 5/FULL; show it again immediately below 5. Initial load, purchase and passive recovery follow the observed wallet energy. Keep the heart/count/FULL label and coin plus unchanged. The existing hidden-button callback guard prevents stale clicks opening More Lives.

Verified with 3/3 focused PlayMode tests (job f05a6ad510be4c6f953c139935a7348d): initial FULL hides the badge, purchase/passive recovery hide it, spending shows it again, stale hidden callbacks cannot reopen the popup, and existing countdown/Shop behavior remains. Real-pointer tests wait a rendered frame after badge reactivation for uGUI raycast registration. The first refresh occurred during Editor Play Mode and exposed stale hot-reload model references; fresh scene runs have no project errors. The preexisting Test Framework BackgroundWatcher exit exception remains. Project validator passes with its existing Request ownership warning; no prefab/art changes.
