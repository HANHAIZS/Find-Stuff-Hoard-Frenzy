---
id: gameplay-countdown
title: Fifteen-minute gameplay countdown and paid extra time
status: Verified
owner: Project
created: 2026-11-24
updated: 2026-11-26
---

# Gameplay countdown

## Goal

Implement the approved compact top-center stopwatch/transparent panel HUD in the shared Gameplay scene and the user-selected Out of Time continuation popup.

## User-visible behavior

All seven rounds start at 15:00. Display remaining active play time, rounded up to whole seconds, with white MikadoBlack numerals, the supplied golden stopwatch and original 55%-alpha timer panel. Keep the smaller approved preview proportions above the three collection bins, inside the safe area, without moving bins/board/bottom toolbar or blocking input. Settings/quit/developer/modal/background/owner-disable time is excluded through the existing active round clock. Pickup animations remain active game time. Won/failed rounds freeze.

At zero, mark failure and show Out of Time! with the existing translucent dim and popup motion. Copy: Get 10 minutes to keep playing!; button coin/900. A valid 900-coin purchase adds 600 seconds and resumes the same board, stash and orders, without another energy charge. Insufficient coins navigate to Shop without an insufficient-coins toast; close/Escape retain failure and return Home, matching the existing failure-popup policy. Each later expiry may buy another 10 minutes; each expiry can charge only once. Restart resets to 15:00. Existing victory rewards/star rules use elapsed active play time, including time after extensions, so extending can still produce one-star wins after 15 minutes.

## Ownership and architecture

LevelModel owns per-round time budget, elapsed time and timeout failure flag; no new saved fields. LevelSystem owns expiry, pick-after-deadline rejection and guarded 900-to-600-second transaction. ExtendLevelTimeCommand is the mutation entry point, consuming existing WalletSystem persistence. Reuse UpdateLevelClockCommand/clock source, no second timer or persistent manager. Preserve developer direct-win override.

FirstLevelView.Countdown partial owns noninteractive HUD rendering, one cached countdown view, lazy timeout popup creation/router callbacks/input gate and owner cleanup. Timeout popup presentation stays under existing Popups/Replace, with no new Canvas or sort owner. Cached dependencies only. Domain status remains Failed while timeout popup is open, so picks and rewards cannot continue behind it. Owner disable, loading, missing-resource and replay paths release only their own input/lifetime state.

## State and persistence

ElapsedSeconds retains its active-clock meaning. Budget starts 900 and increases by 600 on paid extension; expiry clamps elapsed at budget and freezes until successful extension/restart. Save schema/keys unchanged. Wallet follows the existing joint pending-save/retry policy. Full stash failure and timeout remain distinct; buying a stash clear cannot revive a timeout. Paid extension never reconstructs/restarts the round or spends energy. Clock is resumed only after the popup gate closes.

## UI, assets and Inspector impact

HUD prefab Assets/Resources/Prefabs/UI/GameplayCountdownHud.prefab, key Prefabs/UI/GameplayCountdownHud, loaded once by the scene owner and mounted under existing HUD. OutOfTimePopup.prefab under Assets/Resources/Prefabs/UI/Popups, key Prefabs/UI/Popups/OutOfTimePopup, lazily loaded/reused and destroyed with owner. Direct art under Assets/Sprites/UI/GameplayCountdown and OutOfTime; reuse existing original MoreLives/TimerSlot.png and common popup background/header/inset/close/button/coin, with MikadoBlack. Existing scene/popup assets outside these new prefabs remain protected; create/bind via Editor APIs only.

Lanhu source project b5e1a772-e29b-44ec-8014-c9460acec678, design 87f48176-e27c-422f-9b80-ef46430aaccd (时间到失败). The API exposes layer metadata and cover but zero exported individual images. Use original common art and native Sprite slicing of the original cover for its alarm-clock illustration, retaining source provenance; do not use the full black-background screenshot as the popup. New body text is an editable UI label, never baked old 20 secind text. User's stopwatch PNG is imported unchanged.

## Failure, cancellation and performance

No time deduction during paused/background/modal intervals; finalize the last active interval at gate entry. Prevent deadline click/late animation from converting failure into victory. Duplicate/reentrant/stale extension, loading or another modal cannot charge again. Missing HUD/popup uses existing notice/result fallback without blank blocker or credit mutation; restored resources allow retry. Owner hide cancels active presentation and reopens timeout on resume; navigation destroys owned instance/subscriptions. No SDK, network-at-runtime, new save migration or Blender. No per-frame resource loads, hierarchy scans, QFramework resolution or string formatting when displayed second is unchanged.

## Acceptance criteria

- [x] Seven levels start at 15:00 with the compact approved art/alpha/font, safe-area fit and no control/board overlap.
- [x] Shared clock handles deadline boundaries, pauses/background/replay/win and rejects late pickups; zero means failed.
- [x] Timeout popup shows correct art/copy/mask; 900 buys exactly 10 minutes on the same board once per expiry; repeated expiries work.
- [x] Insufficient balance opens Shop, close returns Home; gates, cleanup/reopen/missing-resource fallback and existing storage/victory/developer flows work.
- [x] Conventions, compile, domain/runtime tests, native asset/source audit, screenshots and read-only review pass.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Domain | Deadline/pause/restart/extension/reentry/insufficient/late-win tests | Full EditMode 130/130 passed |
| UI/runtime | Real pointer expiry/purchase/navigation, reuse/cancellation/fallback | New 4/4 passed; final new cases passed in combined regression |
| Art/layout | Sprite/alpha/native binding audit and portrait captures | Seven levels × two portrait sizes; native Popup Valid=True/Issues=0 |
| Regression | Existing victory timing, storage revive, developer and gameplay tests | 38/39 combined; obsolete fixture repaired; affected 5/5 passed |
| Project | Compile, validator, source scope/diff and independent review | Passed; preexisting Request warning only; review issues corrected |

## Out of scope

Different per-level durations, new time-shop products, star-rule changes, automatic level restart, game-state save/resume, new generated art, unrelated existing UI redesign and Foundation package changes.

## Definition of Done

- [x] Correct ownership, scoped prefab/resource lifecycle and failure policy implemented.
- [x] Acceptance and exact runtime/assets verified with fresh evidence.
- [x] Tests, compile, conventions and review pass; hardware/performance limits recorded.
- [x] Changes committed through existing Git workflow.


## Verification evidence — 2026-11-24

- RED new domain tests 0/5 passed against the absent countdown/extension API (b80e87915b104411b8488c8eb73c4317). Countdown plus victory timing GREEN 14/14 (f4fecfd2c48d4b9c92728e0e79cb7933). Full EditMode final 130/130 passed (8f4540df74d94942950ee6f449875f37), including existing wallet/storage/developer rules. The prior developer test manually injected elapsed 901 into an unextended 900-second round; it now also sets a 1500-second budget, preserving its original one-star check in the valid extended state.
- Independent review found Escape missing on timeout and a second clock read after the final item commit. Added the Home Escape branch; a stepped clock test reproduced Won expected/Failed actual (ed92606af97b456db9151e0398b11476). CheckVictory now uses its caller's pre-mutation time snapshot, preventing an empty failed board; all three callers already snapshot first. Final full EditMode includes the GREEN regression. HUD failure now supplies noninteractive Mikado numeric fallback and rejects wrong/nested-Canvas prefabs. Read-only re-review confirmed all findings resolved.
- New PlayMode 4/4 passed (be2dd4c95b6c4590be9871250e209323). Final combined 39-case run (272b368654434dce85a5b2caf7ef0be1) passed 38; the only failure was an old DeveloperPanel test using the pre-More-Lives Action<string> callback for EnergyShortagePopupView.Initialize. Updated that fixture to Action, then all five DeveloperPanel cases passed (b60e6929430c4e3faad115e9f76a0a78). Production code was unchanged after the combined run. Across these runs all 39 selected cases pass; the entire project PlayMode suite was not run.
- Runtime coverage includes initial 15:00, active/pause/background freeze, exact 00:00 failure, preserving partial board/stash/energy across purchase, duplicate click protection, freezing waiting time, fresh 10:00 then 09:59, insufficient-to-Shop, close-to-Home, failed progress unchanged, owner disable/reopen reuse, missing/wrong HUD fallback, missing popup fallback and restoration, deferred presentation while pickup is busy, normal victory/coin rewards/stash revival/courtyard playthrough and developer navigation/force-win.
- HUD geometry/font/input was checked in all seven levels at 720×1560 and 1080×1920: 190×54 at (0,750), noninteractive, above bins and within safe bounds, with no added Canvas. Captures wait for Spine entry and startup notice to finish. See [level 1](../Evidence/gameplay-countdown/level01-720x1560.png), [level 7](../Evidence/gameplay-countdown/level07-1080x1920.png) and [timeout popup](../Evidence/gameplay-countdown/out-of-time-1080x1920.png).
- Native readback confirms all four timeout bindings, MikadoBlack, editable 10-minute wording/900 price, direct Sprite paths and Popup validator Valid=True/Issues=0. Stopwatch bytes and the original cover match their sources; reused TimerSlot preserves center alpha 140/255 with white tint. Alarm is an ordinary native Sprite rectangle over the original cover, retaining its cream backing; no raster redraw or baked old text. The black cover area is not rendered. Source provenance and exact asset paths: [source audit](../Evidence/gameplay-countdown/source-audit.json); [native audit](../Evidence/gameplay-countdown/native-audit.txt).
- Only the two new prefabs/Sprite imports/native alarm Sprite were authored; no existing scene or prefab changed. HUD is loaded once during scene UI creation; timeout is loaded on first expiry and reused. Text formatting occurs only when the whole second changes, and all model/system lookup sites are initialization or Command setup. Alarm source import is 943×2048; Unity reports 5,794,464 bytes for that texture asset in Editor. This is an asset measurement, not Player/device resident-memory profiling; cover stays cached with the popup until owner cleanup.
- Unity compiles without new project errors, project conventions and source diff checks pass with the preexisting MenuNavigationSystem.Request ownership advisory. Unity Test Framework 1.1.33 occasionally logs its known BackgroundWatcher null exception on Play Mode exit (PlaymodeLauncher.cs:113), outside project code. All gameplay/economy QA used MemorySaveStore and deterministic clocks; real-user saves were not changed. No physical-device sweep, Player build, hardware Escape input or profiler frame-time measurement was performed; Escape routing was statically reviewed against the same guarded Home action as the tested close button.

## Shared top HUD revision —2026-11-26

All seven Gameplay levels place the countdown at the safe-area upper-left and the development entry at upper-right. Use a compact32-unit header row (190wide timer,28-point MikadoBlack), with the original timer Sprites. Raise all three baskets24design units, preserving their sizes, category/count children, Spine parenting and every pickup/stash flight endpoint. Keep board/background/item positions and bottom tray/tools unchanged: reserve the new24-unit clearance instead of spending it on additional room lift. Safe-area/resize updates and HUD fallback follow the same layout. Native iPhone11–14 checks cover the header, baskets, noninteractive timer and live input boundary; existing countdown/paid extension and actual first-level solve flows remain valid. No model, save, economy, level data or Canvas changes.

Verification: final focused PlayMode run passed4/4 (job71d594f236ce401182d096785193fb78): native header checks on all15iPhone11–14profiles at level1 plus levels2–7on14ProMax, countdown pause/expiry/paid extension, fallback/close, and live board-input bounds. Actual34-item solve/stash/win/replay/Continue and DEV pause/input/settlement passed in the preceding3/3run (job44f3a614a88d42fca524adad1113c1de). Native captures were inspected for timer spacing, readable text and row separation. The GameplayCountdownHud prefab was authored/read back through Unity; Resources key and Sprite references are retained. Existing Test Framework teardown NullReferenceException and missing AudioListener warnings were observed during intermediate test runs; no new compiler errors. Final evidence: Docs/Evidence/gameplay-countdown/header-layout-2026-11-26.json. No new per-frame allocation/loading; one cached timer RectTransform is positioned only on layout changes. Physical device verification remains unverified.

## Larger upper-left countdown —2026-11-26

Increase numeral font28→42, timer envelope190×32→250×35 and stopwatch29×32→32×35. Widen the original rounded timer panel to198×35 (layout stretching only); retain MikadoBlack, original Sprites and noninteractive HUD. Keep upper-left safe inset12horizontal/1vertical, and all basket/board/DEV/footer positions unchanged. Maximum occupied vertical extent must remain above the existing basket body; mechanical arms may be covered. Verify actual generated numeral vertices as well as HUD bounds on all15iPhone11–14profiles and all7levels.

Verification: final PlayMode run passed3/3 (job28eb696d68c3425d9bf89f3378ba0bc5), including15native iPhone11–14profiles on Level01, Level02–07on14ProMax, actual numeral mesh vertices inside the safe top/basket gap, countdown/paid extension and fallback. All basket sizes/positions remain unchanged. Native prefab authored through BuildHud only; no timeout-popup rebuild. Native iPhone14Pro screenshot inspected; evidence in Docs/Evidence/gameplay-countdown/large-countdown-2026-11-26.json. Foundation validation passed with existing ownership advisory. No added runtime work; Editor fast-play settings preserved. Physical devices remain unverified.

## Stopwatch overlaps the timer panel —2026-11-26

Move the stopwatch right from(-106,0) to(-78,10), enlarge32×35→49×54, and draw it over the left portion of the timer panel. Keep the timer digits/font/frame, envelope and basket positions unchanged. The icon bottom stays within the existing header clearance; its top uses the far-left notch wing, while its right edge remains within the left15percent of the safe width, outside a conservative central70percent top-cutout exclusion. Verify icon bounds stay on the physical screen and above all basket bodies, outside that notch exclusion and left of actual numeral ink on all15supported iPhone profiles/all7levels. No input, gameplay or loading changes.

User follow-up: lower the enlarged clock center from localY10to0, aligning it with the panel center without shrinking or changing horizontal overlap. The circle now extends beside the basket's empty upper-left corner; a full rectangular clock-versus-basket exclusion is too conservative there. Keep the numeral/basket boundary and notch exclusion checks; verify the rounded-corner visual separation in native captures.

Final: user approved the centered-clock visual. Native15-profile/all7level header check passed1/1 (jobfb35a0ea2f434713bff7f7e30101d205), including unchanged49×54size, clock/frame center alignment, panel overlap, notch-wing exclusion, numeral clearance and basket-corner bounds. The preceding enlarged-clock/countdown run passed2/2 (job48234cd17c794313bb8b877de6aa91af). Native captures are recorded with stopwatch-overlap suffix; no runtime/controller/scene/basket/fast-startup settings changes.


## Failure return loading artwork and matched popup feedback (2026-11-26)

User requests the existing MainMenu→Gameplay transition artwork replace black intervals on both storage-full and time-expired returns. Preserve current storage-full .11s press, .22s reveal, actual navigation/readiness wait, .28s dismissal; do not impose the entry transition's .85s progress minimum. Extract the authored MainMenu Blockers/Transition subtree into Resources/Prefabs/UI/FailureSceneTransition via native Editor APIs, retaining original background/logo/progress art and layout. UiSceneFade remains the transient cross-scene input blocker; load only this small prefab on demand, show progress to 90% during reveal, hold below 100% until destination is ready, then 100% while dismissing. No black fallback: missing/invalid transition resource rejects navigation and leaves the existing failure popup actionable. Exceptions/rejected navigation retain existing cleanup/recovery. No scene loading rules, cost, saves or startup preload changes.

Timeout presentation matches StorageFullFailurePopup: .58 dim, .34s elastic entrance (.76→1.06→1), .20s close, .22s opacity fade, visible .88 press/1.06 rebound and .11s delayed action with cancellation/reentrancy protection. Preserve title/alarm/10-minute copy/900 price and current layout. Both Home and insufficient-balance Shop paths use the same transition, retaining failed state/coins. Exact native bounds and focused PlayMode navigation/revive/callback failure/shared-motion tests verify behavior; no physical device claim.


User reference refinement: both failure popup dims now use **black alpha 0.85** (15% background transmission), matching the supplied darker modal reference. This supersedes alpha 0.58 above. Popup contents remain fully opaque; transition artwork and timing are unchanged.


Final user steering: all game popup masks use the actual MainMenu Settings dim, **black alpha 0.97**, superseding the intermediate 0.85 reference estimate. Native audit found six existing popups already match; update StorageFull/OutOfTime production prefabs and their builders from the existing convention profile. Match the runtime fallback Result Modal and Developer overlay too. Tutorial cutout masks and toast backgrounds retain their distinct non-popup roles.


## Final failure-transition and mask verification (2026-11-26)

Both failed-round returns now display the MainMenu's original illustrated loading art instead of black, retaining .11s press, .22s reveal, actual readiness and .28s dismissal. Timeout feedback matches full-storage feedback. All **8** production popup dim colors exactly equal MainMenu Settings **RGBA(0,0,0,.97)**; runtime Result fallback and Developer modal use the same value. Original MainMenu prefab and art remain unchanged. Guides/Toasts are distinct roles and retain their existing presentation.

Final combined boundary run passed 18/19 (`84b675975e1346dea77f5bac6335cc7f`); its new native progress assertion caught a slow first frame skipping the reveal endpoint and leaving 1%. Fade now commits 90% at reveal completion regardless of frame count. All four affected scenarios passed after repair (`1508e23f841d44cc89c48a1455e4b327`): real storage and timeout Home transitions, exception cleanup, and iPhone 11/12 mini/13 Pro Max/14 Pro native bounds/captures. Other focused purchase/Shop/reuse/shared-motion cases passed in the combined run and did not change after the endpoint repair. No full-project suite or physical device claim.

Native captures of timeout and illustrated loading on all four devices are saved; iPhone 14 Pro captures were visually inspected. Native readback confirms exact source-art references, matching mask colors and no modified scene/MainMenu prefab. Project validator passed with the existing MenuNavigationSystem ownership advisory, compilation/latest Console contained no errors, source/native whitespace checks passed, and fast Play options remain 1/1. Dependency lookups remain initialization-only. The transition is first-use Resources key `Prefabs/UI/FailureSceneTransition`; its transient Canvas/root is destroyed after navigation or recovery. No startup preload, new texture, gameplay rule, economy or save change. [Evidence](../Evidence/failure-return-transition/verification.json).
