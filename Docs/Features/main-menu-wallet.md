---
id: main-menu-wallet
title: Main menu coins and energy
status: Verified
owner: Project
created: 2026-11-18
updated: 2026-11-26
---
# Main menu coins and energy

Historical recovery revision, 2026-11-20: one point per fifteen minutes; zero-energy restriction and the 900-coin one-point refill are specified and verified in [zero-energy-popup.md](zero-energy-popup.md). The November 18–19 implementation/evidence entries below retain their original ten-minute historical values. Existing saved absolute deadlines are honored; following intervals use fifteen minutes.


Current behavior revision — 2026-11-24: wallet plus routing, More Lives presentation/live countdown and 900-coin full refill supersede the historical free-plus/one-point/fixed-timer behavior below. See [more-lives-refill.md](more-lives-refill.md) for the current contract and verification. Existing fifteen-minute natural recovery and save schema remain.

## Goal
Add the user-supplied coin, heart, amount-panel and plus sprites to the top of the existing five-page main menu. Use MikadoBlack and reference brown numbers.

## User-visible behavior
- New wallet starts with 1600 coins and 5 energy. Coins plus adds exactly 1600 per click; energy plus adds one up to 5. Full energy reads FULL in uppercase.
- Below 5, recover one point every fifteen minutes, preserving the partial interval and counting elapsed time across menu navigation, scene changes and application restarts. At 5 stop recovery and clear the deadline.
- Show both wallet groups on Home and Coins only on Shop; hide both on Rank, Team and Levels, below Safe Area. Keep page headings/grid below the HUD. No avatar/settings added. Coin/energy HUD centers match the reference with icons overlapping the left bezel and 40-unit plus badges at their lower-right; numeric ink sampled from the reference is RGB(173,93,45).
- Persist balances and next recovery deadline in an independent version-1 wallet slot without changing the existing progress save.
- User confirmed each start costs one energy and zero blocks entry. Charge successful entry/replay/next-level once; returning Home is free. Validate destination before spending, ignore duplicate requests during load, and refund a failed load. A blocked in-level retry/next action preserves the current round and provides a Home action so the player can reach the refill HUD.

## Out of scope
Purchases, ads, IAP, currency spending/rewards, settings, server economy/anti-cheat, notifications.

## Ownership and architecture
| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| Mutations | Commands | Commands/Wallet | Add and recover/persist commands |
| State | Model | Models/Wallet/WalletModel, WalletSaveData | Balances and UTC recovery deadline |
| Rules | System | Systems/Wallet/WalletSystem | Caps, fixed increment and elapsed recovery |
| Repository | Utility | Utilities/Wallet/WalletRepository | Existing Foundation Save envelope/backup |
| UI | ViewController | MainMenuView.Wallet.cs | Cache model once, subscribe/cleanup, send commands |
| Asset authoring | Editor | Editor/Menu/MainMenuWalletBuilder.cs | Patch existing prefab using Unity APIs |
| Shared infrastructure | Foundation | Existing Core/Save | No package changes |

## State and persistence
Slot clutter-hunt-wallet, envelope v1, fields coins (nonnegative int), energy (0..5), nextEnergyAtTicks (UTC DateTime ticks; 0 at full). Missing data uses defaults; corrupt primary recovers backup. Unrecoverable/newer data is preserved with a nonblocking notice and session-only changes. Failed writes retain pending state and retry at explicit pause/menu-entry boundaries. Adding energy does not reset a running partial recovery interval. Numeric additions reject integer overflow. Backward clock movement never grants energy and reanchors the next point to at most ten minutes from current time.

## UI, prefab, scene, and Inspector impact
Direct sprites under Assets/Sprites/UI/MainMenu/Wallet, referenced by MainMenuPage.prefab. Existing MikadoBlack direct font reference. HUD under Content/Layers/Pages/SafeArea/WalletHud; it shares Pages loading gate, creates no new canvas or modal. MainMenuView owns subscriptions and one-per-second recovery polling while alive; owner destruction releases subscriptions. Four sprites load with the scene, no repeated asset lookup. Existing navigation, outlines, colors, timing, buttons, gameplay scenes and Inspector bindings are protected except moving page headings/grid below the added HUD. No Resources keys or popups introduced.

## Integrations and failure behavior
No network/SDK/hot-update dependencies. Every click remains a project Command; loading blocks additions. Save failure uses existing Toasts and keeps visible balance. Offline restore is capped at 5 and uses a persisted deadline; no per-frame storage writes.

## Performance considerations
One recovery check per second in the menu, arithmetic only until a point is earned. Write on mutation/recovery, retry on menu entry/pause. No UI scans or repeated dependency lookups in render callbacks.

## Acceptance criteria
- [x] Initial 1600/FULL, fixed increments and cap match user instructions.
- [x] Fifteen-minute, partial-interval, multi-point/offline and backward-clock recovery behave as specified (2026-11-20 revision in zero-energy-popup.md).
- [x] Balances/deadline persist separately from progress, including corruption/write-failure recovery.
- [x] Real pointer hits add once, HUD persists across tabs and reloads, headings do not overlap.
- [x] Supplied art, brown MikadoBlack labels and both portrait aspect ratios verified.
- [x] Original tests, project convention check and compilation pass.

## Verification matrix
| Boundary | Evidence required | Result |
| --- | --- | --- |
| Model/rules/save | Initial/add/cap/recovery/save tests | 44 EditMode passed, wallet-edit-final.xml |
| Runtime UI | Actual pointer hits, reload/tab persistence and blocked input | 15 PlayMode passed, wallet-play-verified.xml |
| Layout | 720×1560 and 1080×1920 screenshots | Rendered and visually inspected |
| Regressions | Existing EditMode/PlayMode suites | Existing cases included in 59 passing tests |
| Project | Convention validation, compile and prefab checks | Staged validation 0 warnings; prefab build/compile passed |

## Definition of Done
- [x] Project roles and only one existing architecture preserved.
- [x] All confirmed acceptance criteria implemented and verified.
- [x] Asset paths/lifecycle and persistence behavior recorded.
- [x] Backup and guarded installation complete.
- [x] Unavailable device checks reported; Verified only after required evidence.

## Verification evidence

- Initial wallet/recovery tests failed before the capability existed; 44 EditMode cases pass after implementing cap/additions/recovery/entry rules, save round-trip, future version preservation, corruption recovery, failed writes and failed backup-repair retry.
- Independent review found zero-energy modal escape and failed backup repair edge cases. Both were reproduced before the fixes. The existing Replace result modal now reveals a Home icon on insufficient energy; repair failure keeps the validated backup in memory and retries via Restore without rotating corrupt primary over the backup.
- The user explicitly confirmed every start consumes one energy and zero prevents start. Entry/next/replay each charge once; returning home is free and failed scene loads refund.
- Rendered 720×1560 and 1080×1920 layouts inspected. Existing nav geometry/font/white-border settings preserved; reference brown sampled as RGB(173,93,45). Four original PNGs copied exactly, labels use MikadoBlack.

The newly revealed modal Home button is clicked only after a rendered frame, as required for uGUI raycast depth (observed -1 before rendering, 54 afterward). No runtime input bypass introduced. Physical-device suspension, clock behavior and safe-area checks remain device verification; deterministic clock tests cover elapsed recovery and editor screenshots cover both stated viewports.

Installation: 41 changed/new files installed after baseline-hash checks, with ClutterHunt-金币体力系统接入前备份.zip preserving previous files and manifest. Live Unity compile completed with zero console errors; live project convention check passed with zero warnings. Prefab readback verifies authored 1600/FULL, MikadoBlack, RGB(173,93,45), both plus bindings, max5, increment1600 and recovery period10 minutes. Source level scenes, encrypted data and item sprites were not modified.

## Energy display revision — 2026-11-19

User requests the remaining count inside the heart and the recovery countdown in the panel to its right. Show white outlined MikadoBlack 0–5 centered in Energy/Icon; the right panel uses dark-red MikadoBlack mm:ss for the next point, or FULL at 5. Preserve the 10-minute rule, partial intervals, persistence, commands, plus badge/icon positions, coin UI and all unrelated page content.

Ownership: WalletSystem provides a read-only seconds-until-next-point query from its existing cached model/clock. MainMenuView.Wallet caches WalletSystem at initialization, renders the heart count on energy changes, refreshes the right label after commands and once per second using the existing wallet tick. No extra model/save schema, timer, dependencies, popup, Canvas or repeated dependency lookup. Existing Pages gates/lifecycle/subscription teardown stay unchanged. No network/SDK changes.

Prefab scope: direct Assets/Prefabs/UI/MainMenuPage.prefab, existing Pages/SafeArea/WalletHud/Energy. Add Icon/Count, bind new energyCountLabel, and restyle only Energy/AmountPanel/Balance. Keep all coin and unrelated controls byte-identical. MainMenuEnergyDisplayBuilder patches through Editor APIs; base wallet builder calls the patch for regeneration. No new image assets or Resources keys.

Acceptance: 5/FULL initially; spending displays 4/10:00 then real countdown; manual additions keep a partial interval and full stops countdown; recovery shows the new count and next interval without stale values; offline/reload retains the deadline; zero shows 0 and a timer; both portrait layouts have readable numbers, no overlap or lost plus hitbox. Focused deterministic-clock runtime checks, existing recovery tests, prefab diff, screenshots, compilation and convention validation required. Physical-device suspension/safe-area remains a manual check.

Revision verification in progress: final PlayMode 28/28 passed, full/zero/countdown/partial addition/offline reload/rounding/recovery and coin-add-triggered recovery covered. Both Energy-720x1560.png and Energy-1080x1920.png rendered and inspected. Prefab validator Valid=True/Issues=0; project conventions passed with 0 warnings. Final EditMode 53/53 passed. Guarded live installation completed below. Work in fresh APFS clone and guard installed hashes against live changes; preserve backup before installation.

Independent code review identified synchronous energy observers seeing an expired deadline when a coin addition triggered recovery. A focused regression failed with 00:00 instead of 10:00 before the fix. WalletSystem now publishes the next deadline before energy observers are notified; the final PlayMode suite passes. This changes notification consistency only, not earned amounts or ten-minute recovery rules.

Prefab scope audit: only the existing Energy Icon child list, Energy right label size/color and root energyCountLabel binding change; five new Count-related serialized documents; no removals. Coin UI and all other existing serialized documents are byte-identical. Cached WalletSystem lookup occurs only during BindWallet. Existing one-per-second tick is reused; no per-frame lookups or additional save writes/timers introduced. Physical-device background/safe-area behavior remains unverified.

Energy display revision installed 2026-11-19: 11 changed/new files, guarded baseline hashes and exact post-copy verification passed. Backup: /Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-体力倒计时接入前备份.zip. Live Unity refreshed, compiled and returned idle; console returned 0 error entries. Live prefab readback confirms heart count 5, MikadoBlack 44, non-raycast label, right panel FULL with dark-red ink, icon (-54,6) and plus (-38,-24) unchanged. Live project validation passed with 0 warnings. Final tests: 28 PlayMode + 53 EditMode passed; evidence and screenshots in /Users/zhangshuai/Documents/ChatGPT/Hunt/EnergyCountdownUI. No scene, image, save schema or Foundation package changes. Runtime evidence comes from the tested isolated project with exact installed content; no live Play Mode launch was needed.

## Reference typography refinement — 2026-11-19

User supplied a new HOME reference and requests only energy recovery text color and start-label color/size. Sampled energy glyph dominant RGB bucket 172/92/44 agrees with existing coin ink RGB(173,93,45); use that exact authored brown for countdown and FULL. Heart count stays white. Home PlayButton/ProgressLabel uses MikadoBlack 64 (was 57), warm white RGB(253,254,250), green outline RGB(20,95,0) with 3-unit offset (was 1.5). Preserve dynamic Level N caption, all button geometry, callbacks, energy timer/rules, icons and other pages.

Scoped Editor-only presentation patch on Assets/Prefabs/UI/MainMenuPage.prefab; update the energy display builder and menu builder source for repeatable authoring. Existing MainMenuView and WalletSystem are unchanged. No new runtime component, model, Command, System, image, Resources key, material, Canvas or subscription. Existing layer/input gates and scene lifetime unchanged. No save/network/SDK effects or runtime performance cost.

Verify exact prefab Text/Outline values, protected-document diff, compilation and conventions; inspect rendered countdown and HOME screenshots at 720x1560 and 1080x1920. No new automated tests for this reversible visual-only adjustment; reuse existing layout/capture verification. Physical-device checks remain unverified. Refinement verification: existing double-portrait capture test passed 1/1; screenshots rendered and inspected at both ratios. Prefab validation Valid=True/Issues=0, isolated compile succeeded, convention validation passed with 0 warnings. Exact diff changes only two Text documents and one Outline document; no objects added/removed or protected properties changed. No new runtime code or save/performance behavior. Guarded live install completed: 6 files installed with baseline guards and exact verification; backup ClutterHunt-主页字体接入前备份.zip. Live Unity compilation completed with 0 console error entries. Exact live readback: energy RGB(173,93,45); Play MikadoBlack64, fill RGB(253,254,250), outline RGB(20,95,0), distance(3,-3). Live convention validator passed with 0 warnings. Evidence/screenshots: /Users/zhangshuai/Documents/ChatGPT/Hunt/MenuTypographyUI.


## 2026-11-20 per-tab visibility revision

The wallet presentation now follows [menu-wallet-tab-visibility.md](menu-wallet-tab-visibility.md): Home shows Coins and Energy, Shop shows Coins only, Rank/Team/Levels show neither. Each hidden group includes its image, amount/countdown and plus button. Returning Home restores the existing instances and current values. Wallet recovery and persistence continue unchanged. Earlier all-tabs visibility evidence is historical; current regression and screenshot evidence is in the linked spec.


## Victory returns entry energy (2026-11-26)

User requests winning returns1energy; every other rule remains. Entry/restart/next still costs1, failure and voluntary quit do not return it, failed scene loading still refunds. Commit the return immediately when LevelSystem transitions a round to Won, independently of Continue/coin claiming. Reuse WalletSystem.RefundEnergy for max5, natural recovery before credit, retaining partial deadlines below5, clearing atFULL, persistence and write-retry behavior. Guard an already-won round before victory processing so duplicate/reentrant callbacks cannot return twice. Starting/resetting a round enables a fresh victory. Developer direct-pass follows the shared win path. No new save schema, UI, prefab or runtime dependency lookup.

Verification: tests first for once-only return and persistence, partial timer retention, naturally-full cap, timeout/storage failure unchanged, restart/next/quit/loading regression. Runtime MainMenu victory checks cover HUD/progress binding. No UI layout changes or physical-device work required.

Verified 2026-11-26: tests first failed3new victory cases, then43/43EditMode (wallet/navigation/coin-reward/countdown) and28/28PlayMode (actual MainMenu progress/FULL plus settlement/Continue/restart/quit) passed. Runtime change is restricted to the shared LevelSystem.CheckVictory: reject already-won rounds, then return1energy through cached WalletSystem after marking Won. Existing entry/failure/quit/navigation paths are untouched. Console0errors, source diff check and foundation validation pass (existing ownership advisory). No UI/prefab/save-schema changes; no new per-frame work or dependency lookup. [Evidence](../Evidence/victory-energy-refund/verification.json).
