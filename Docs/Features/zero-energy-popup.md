---
id: zero-energy-popup
title: Zero energy play restriction and refill
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---
# Zero energy play restriction and refill


Current behavior revision — 2026-11-24: wallet plus routing, More Lives presentation/live countdown and 900-coin full refill supersede the historical free-plus/one-point/fixed-timer behavior below. See [more-lives-refill.md](more-lives-refill.md) for the current contract and verification. Existing fifteen-minute natural recovery and save schema remain.

## Goal
Prevent zero-energy play using the supplied modal and offer one energy for 900 coins. Change natural recovery to one point per fifteen minutes.

## User-visible behavior
When a player with zero energy tries Home Play, an unlocked Levels entry, in-level replay or Next, retain the current page/round and show the supplied modal. Reuse the existing blue background, title bar, cream inset and red close. Exact reference copy: Setting, Time to next life!, 15:00 and 900. Heart art contains 0. The popup timer is deliberately fixed at 15:00; the Home HUD retains its real remaining-time countdown.

User confirmed: spend 900 coins for exactly one energy point. On success close the popup; do not auto-start or spend that point. Insufficient coins keep the popup and wallet unchanged with the existing Toast. Duplicate, stale and loading input must not buy twice. Natural recovery while open dismisses the zero-energy popup without a coin charge.

## Ownership and architecture
- Command: SetEnergyShortageOpenCommand and BuyEnergyCommand mutate transient gate and wallet through WalletSystem.
- Model: MenuModel.EnergyShortageOpen is transient; no new save schema/version. Existing wallet transaction persists coins, energy and deadline together.
- System: WalletSystem changes recovery interval from 10 to 15 minutes and owns the atomic 900-coin/one-energy rule. Existing absolute next deadline remains honored (including an in-flight old 10-minute deadline); subsequent intervals use 15 minutes. No retroactive deadline reset.
- ViewController: EnergyShortagePopupView renders supplied art, forwards Commands and fits the existing Canvas; EnergyShortagePopupHost owns first-use resource loading, cache, router registration and disposal. MainMenuView and FirstLevelView partials invoke it only after failed energy entry.
- Foundation: consume existing UiPopupRouter Replace, no shared package edits. No Events/SDK/network/Blender needed.

## UI, prefab, scene and Inspector impact
New Assets/Resources/Prefabs/UI/Popups/EnergyShortagePopup.prefab, key Prefabs/UI/Popups/EnergyShortagePopup. Inactive root with CanvasGroup, DimBackground and PopupContent; no Canvas, no startup prefab hard reference. First-use load/reuse/teardown per scene owner. Shared host takes a configurable serialized Resources key from each owner. Existing Popups host and canvas ordering; full-screen dim; safe centered popup. In-level result remains visible beneath and regains input on cancel; its input is gated while shortage is open. Loading remains higher priority.
New Sprite files Assets/Sprites/UI/EnergyShortage/ZeroHeart.png, Clock.png, TimerSlot.png copy user source bytes unchanged. Green button reuses MainMenu/Shop/PurchasePopup/ContinueButton.png, coin MainMenu/Wallet/Coins.png, background/title/close MainMenu/Settings and cream inset LevelQuit/Inset.png. Existing MikadoBlack font. No existing prefab or scene authored values need change. Editor/EnergyShortagePopupBuilder authors only the new prefab through Editor APIs.

## State, persistence and failure behavior
Never gate/replace the existing UI until resource, component and bindings validate. Missing/wrong prefab/host/init failure cleans failed instances, shows a Toast and allows retry. Close, Escape, owner disable/destruction release only this gate. Passive recovery continues while modal is open; no timeScale mutation. Failed saves retain pending wallet state for explicit retry, following existing wallet policy. No forced unload or new save version.

## Out of scope
Automatic level entry after refill; real countdown in the popup; shop/payment changes; changes to energy max5 or free plus policy; unrelated controls; Foundation and Blender.

## Performance
One lazy cached instance per scene; dependencies cached at initialization; open popup checks wallet once per second, geometry only on viewport/safe-area/parent changes. No per-frame dependency lookups or scene scans.

## Acceptance criteria
- [x] Zero entry/replay/Next blocked; supplied artwork, reference copy and layout verified at 720x1560 and1080x1920 in MainMenu and Level03.
- [x] Close restores original page/result; underlying and stale actions blocked.
- [x] 900 coins buys exactly1 energy once, persists and closes without auto-start; insufficient balance is unchanged.
- [x] 15-minute natural recovery, offline remainder, cap and legacy deadline work; popup always displays15:00.
- [x] Lazy reuse, missing/wrong resources and missing-host retry, loading composition and owner cleanup verified.

## Verification matrix
| Boundary | Required evidence | Result |
| --- | --- | --- |
| Conventions/compile | Python validator, Unity console | Validator passed with 0 warnings; console 0 error entries; compiled runtime/tests and native prefab validator Valid=True/Issues=0 |
| Rules/save | EditMode deterministic-clock and transaction tests | Full EditMode 63/63 passed, job e769c49bf4e541dc900a01e621e46f80; exact purchase, duplicate/gate rejection, failed-save retry, fifteen-minute/offline/legacy recovery |
| Runtime | Real pointer entry/refill/cancel/result gates/reuse/failure/lifecycle | Four EnergyShortagePopupPlayModeTests and related MainMenu/EnergyCountdown cases pass; full PlayMode job bc2e60ebe1174a07a37c740ee1461750 |
| Art/layout | Source hashes, native readback, double portrait screenshots | Source PNG bytes identical; protected prefabs unchanged; native binding/art/font readback and MainMenu/Level03 captures at both viewports |
| Regression | Full project EditMode/PlayMode; report baseline failures | EditMode 63/63; PlayMode 45/47, only the two previously recorded Level05/06 ExtraStorage raycast failures remain |

## Definition of Done
- [x] Project roles, Resources lifecycle and authored assets preserved.
- [x] Acceptance verified; compile/conventions pass; tests/evidence reported, with unrelated baseline failures identified.
- [x] Manual device input/safe-area/profiling limits reported below.

## Verification evidence — 2026-11-20

Evidence directory: /Users/zhangshuai/Documents/ChatGPT/Hunt/EnergyShortagePopupUI. editmode-result.json and playmode-result.json contain the final full-suite responses; prefab-readback.json, console-errors.json and asset-audit.json record native validation, console and source/protected hashes. Screenshots: MainMenu-720x1560.png, MainMenu-1080x1920.png, Level03-720x1560.png and Level03-1080x1920.png. Pre-change sources and protected hashes remain in backup/.

Red evidence was observed before implementation: the fifteen-minute test recovered too early at ten minutes; the new Home Play test could not find the popup. Green verification covers Home and Levels entry, failed Replay and won Next, cancellation/result restoration, loading and competing gates, stale/duplicate input, exact 900-to-one purchase and persistence, insufficient coins, natural recovery without coin charge, lazy reuse, missing/wrong resource and missing-host retry, owner disable/destruction and all four portrait captures. The legacy retry test needed a rendered frame before clicking a newly activated Graphic, matching the existing uGUI raycast-depth convention; its focused rerun and the full suite pass.

Remaining regression failures are unchanged from the recorded baseline: ExtraStoragePlayModeTests.FifthLevelStillShowsTheExistingAdControls and ExtraStoragePlayModeTests.SixthLevelUnlocksEachExtraAndRestartRestoresTheButtons, both reporting an empty Locked Order raycast at ExtraStoragePlayModeTests.cs:86. They are outside this feature.

The new popup is the only authored prefab added. MainMenuPage.prefab, LevelQuitPopup.prefab and ShopPurchasePopup.prefab hashes match the pre-change record. All three supplied new PNGs match source bytes. Existing green button, coin, background, title, inset, close and MikadoBlack font are reused by direct prefab references; no Foundation package or Blender changes. Runtime mutation stays in project Commands/WalletSystem. MainMenuView/FirstLevelView partials own input and lifecycle; no additional Canvas, startup preload or scene asset changes.

Manual limits: physical-device cutouts/safe area, hardware Back/Escape, real application suspension/clock changes and profiler measurements were not exercised. Editor portrait captures, command guards and deterministic-clock tests cover the corresponding logic. Performance review confirms cached dependencies, one lazy popup per owner, one-second wallet polling and geometry recomputation only when viewport/safe area/parent transform changes; no measured frame-time claim.
