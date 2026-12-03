---
id: freeze-time-tool
title: Freeze time tool with reused Arrowfall effects
status: Verified
owner: Project
created: 2026-11-27
updated: 2026-11-30
---

# Freeze time tool with reused Arrowfall effects

## Goal
Reuse the ARROWFALL frozen-watch effect in Clutter Hunt, replacing the alarm/watch with the user-supplied purple snowflake stopwatch. Add only a few cracks to the original screen ice border; adapt its same frosty material into a compact countdown frame.

## User-visible behavior
- Freeze time is available from the third toolbar slot on every level. It displays the purple stopwatch. All four tools are now available: fan, basket swap, freeze and magnet.
- Clicking immediately holds the existing countdown. Purple watch pops out, pauses at center, then arcs to the timer in the original 1.4-second sequence.
- Arrival reveals the original ice-border artwork with about six small added cracks, the countdown ice frame, impact snowflake, 36 drifting flakes, original impact audio and a shrinking freeze bar. The settled watch is the same supplied purple Sprite.
- Ice lasts 60 seconds after arrival; the normal countdown resumes as the original 0.4-second thaw and thaw cue play. The original gold clock returns afterward.
- Settings/modal/developer/application suspension holds the clock/effect. Repeated activation is rejected until thaw ends. Existing board collection and gestures remain available. Restart, terminal result, disable and destruction clear transient effects and clock hold.

## Out of scope
Inventory, purchases, save migrations, Foundation changes, source ARROWFALL edits, UI layout/proportion changes and further redesigns of the original ice border. Rejected fully regenerated frames are not installed.

## Ownership and architecture
| Responsibility | Owner | Files |
| --- | --- | --- |
| State mutation | Commands | Commands/Levels/BeginLevelTimeFreezeCommand.cs and CancelLevelTimeFreezeCommand.cs |
| Runtime state | LevelModel | Models/Levels/LevelModel.cs: FreezeSecondsRemaining, reset on new round |
| Clock rules | LevelSystem | Systems/Levels/LevelSystem.Freeze.cs and existing UpdateClock/CheckVictory |
| Presentation/input | FirstLevelView | ViewControllers/Levels/FirstLevelView.Freeze.cs; hooks in existing view, StorageHud and Settings partials |
| Animation | View presentation helper | ViewControllers/Levels/FreezeTimePresentation.cs reused from Arrowfall LevelFreezePresentation |

One ClutterHuntApp architecture remains. Commands resolve LevelSystem on execution; the view caches settings when binding. No new System registration, Event or Utility is needed. Model writes stay in Commands/Systems.

## State and persistence
FreezeSecondsRemaining is round-local, including launch and 60-second hold. Each active clock tick subtracts frozen time before charging elapsed time; a tick crossing the end charges only the remainder. Inactive intervals advance neither clock nor freeze. Terminal states and reset clear the hold. Existing elapsed/star/timeout/revival behavior and save schema stay unchanged. There is no inventory charge.

## UI, prefab, scene, and Inspector impact
- Resources template: `Assets/Resources/Prefabs/UI/Effects/FreezeTime.prefab`, key `Prefabs/UI/Effects/FreezeTime`. First valid click loads it, validates all references before the Command, creates one view-owned presentation and reuses it. Missing/incomplete template leaves time unchanged and allows retry. Owner destruction releases generated objects and audio.
- Direct art: `Assets/Sprites/UI/FreezeTime/CrackedScreenFrame.png`; native `CountdownIceFrame.asset` reuses its texture via slicing. `SnowflakeParticle.png` and `ImpactSnowflake.png` are byte-identical copies from ARROWFALL. Audio: `Assets/Art/Audio/FreezeTime/Impact.wav` and `Thaw.wav`, copied unchanged.
- Imagegen edited only the original ice-border image with a few modest cracks. Both initial redesign rounds are discarded. Native sliced countdown Sprite keeps a clear middle for live white digits and adapts the same original material without a second raster asset.
- Purple watch source: `Assets/Sprites/UI/MainMenu/Shop/StarterBundle/Freeze.png`, matching the user's supplied image; used for source, flight and settled display. Temporarily hide the existing gold clock, then restore its enabled state on thaw/cancel.
- Existing Effects hosts screen frost, snow and flyer; physical viewport bounds are mapped into that safe-area host. Timer-local frame/watch/progress use the current countdown root. All new Graphics disable raycasts; no Canvas, sorting owner, modal/input gate or raycaster is added. Existing parent input gates remain authoritative.
- Preserve existing scenes/prefabs, all authored HUD positions/sizes/aspect fitting, main menu, board, baskets, safe-area policy and device settings. No Inspector tasks remain. Native APIs authored and read back the new Sprite and art-only prefab.

## Integrations and failure behavior
Local assets only; no network or SDK changes. Sound setting controls both original cues; Settings/background pauses audio and progress. Missing resources do not start a freeze. Repeated clicks during launch/hold/thaw are gated. Win/failure/restart/disable/unload reset visuals, restore the normal stopwatch and remove any timer hold.

## Performance considerations
One first-use template load, fixed 36-flake pool and reused audio/presentation per view. No per-frame resource loads, scene scans or QFramework dependency resolution. Per-frame work is the original bounded transform/color sampling plus cached viewport geometry. No physical-device/GPU profiling claim.

## Acceptance criteria
- [x] The third tool shows the purple stopwatch and can be used through the normal gameplay HUD. The first tool is now the fan, the second basket swap and the fourth the magnet (see fan-return-tool.md, basket-swap-tool.md and magnet-tool.md).
- [x] Original flight, impact, snow, hold and thaw rhythm retained and checked against the supplied full video.
- [x] Original screen ice receives only small crack edits; transparent center and original material retained.
- [x] Countdown frame uses the same original material and leaves digits readable.
- [x] Immediate hold, cross-boundary resume, repeat guards, suspension, terminal/reset/disable cleanup verified.
- [x] Existing timeout/paid extension/navigation regressions pass; effects never intercept input.
- [x] iPhone 14 Pro Simulator restored with matching canvas/device pixels and inspected runtime screenshots.

## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Fake-clock rules and victory | GameplayCountdownTests + VictoryTimingTests | 18/18 passed |
| Real freeze interaction/lifecycle | ExtraStoragePlayModeTests.FreezeReusesPurpleWatchHoldsTimerAndCleansUpAfterThaw | 1/1 passed |
| Existing countdown/timeout/revival/navigation | Four focused GameplayCountdownPlayModeTests | 4/4 passed |
| Native art/prefab | Four Sprite refs, two audio refs, no Canvas, raycasts false, center alpha 0 | Passed |
| Final visuals | Actual pointer activation in iPhone 14 Pro 1179×2556 Simulator; flight/frozen/thawed captures | Inspected |
| Compilation/Console | Fresh Unity compilation; final Console error query | 0 errors |
| Conventions | validate_game_foundation_project.py and git diff --check | Passed; existing MenuNavigationSystem Request advisory |
| Physical devices/performance profile | Not performed | Unverified |

## Definition of Done
- [x] Final scope, ownership, state/resource/UI lifecycle and failure paths documented.
- [x] Runtime/clock checks and focused regressions pass; pre-implementation missing-command regression observed.
- [x] Native assets, PNG transparency and actual viewport screenshots checked.
- [x] Convention/compile/source-diff checks pass; manual limits reported.

## Evidence
[Effects verification](Evidence/freeze-time-tool/effects-verification.json), [source hashes and reuse](Evidence/freeze-time-tool/reuse-provenance.json), [flight](Evidence/freeze-time-tool/iPhone14Pro-flight.png), [frozen](Evidence/freeze-time-tool/iPhone14Pro-frozen.png), [thawed](Evidence/freeze-time-tool/iPhone14Pro-thawed.png).

Reference: `/Users/zhangshuai/Movies/2026-11-27 16-03-30.mov`, 14.366 seconds; sampled reference confirms pop-out/flight, held timer with border/snow, then clean thaw. Original ARROWFALL project remains unchanged. The earlier icon-only evidence is retained in this evidence directory.

## Countdown layering and watch handoff — 2026-11-27
User requests the complete countdown icon/frame/digits render above screen ice, and the normal gold stopwatch stays visible until the purple frozen watch covers it. During this bounded presentation change, FreezeTimePresentation temporarily mounts the existing countdown root immediately above the screen-effect root in the existing Effects host, preserving world geometry and the existing safe-area fitter. Restore its original parent/sibling after thaw, reset, cancellation or owner disposal. No new Canvas, sorting override, input surface, prefab or art changes. Controller hides the original watch only after the presentation reports arrival, after the purple settled icon has been activated in the same frame. Keep flight/hold/thaw timings and gameplay rules unchanged.

Verification: extend the existing real freeze PlayMode test with flight-time gold visibility, actual render-depth ordering for icon/frame/digits above screen frost, stable geometry, and original HUD parent/sibling restoration after thaw and disable. Retain current device selection and preview proportions; stop Play Mode after validation.


Layering/handoff verification completed: existing full freeze PlayMode test passed 1/1, job `068091e58d814406afa2eb5ca01f4f8f`. The updated test first failed before implementation because the gold clock was already hidden during flight (job `88e402783d964e1b8ed998162f81a3ef`). Final checks assert gold visibility at 0.5s; purple settled icon and hidden gold after arrival; the entire timer shares the Effects host above the screen-effect root; actual CanvasRenderer absoluteDepth of purple watch, frozen frame, digits and normal panel is greater than the screen frost depth. World position/scale stay fixed, and original HUD parent/sibling and normal clock return after thaw and disable. Existing Settings hold/resume, repeat gating and countdown resume checks pass within the same flow. No per-frame resource/dependency lookup, allocation or extra Canvas was introduced. Console returned 0 errors; project validator and diff check pass with the existing Request ownership advisory. Apple iPhone 11, scale43, fit-to-screen and portrait orientation were restored exactly; Play Mode is stopped. Physical-device checks remain unverified. [Evidence](Evidence/freeze-time-tool/layering-handoff-verification.json).


## Stronger falling snow — 2026-11-27
User requests stronger snowflake drifting/falling. Reuse existing SnowflakeParticle art and animation host; increase the reused fixed pool from 20 to 36 and introduce three sizes/alpha/speed strata. Snow falls downward with gentle horizontal sway and alternating rotation, across edge-biased lanes plus a smaller central population. Fade at offscreen wrap boundaries, retain the initial impact burst and blend into continuous snowfall. Hold remains 10 seconds, pauses freeze snow in place, and existing thaw clears it. Preserve timer foreground/handoff, ice frame, sound, all layouts and resource references. No new art, Canvas, subscriptions or per-frame allocations/lookups; update loop remains bounded over 36 cached Images. Verify downward motion of visible flakes in the existing full-freeze PlayMode test, plus the current pause/cleanup/layering regression; inspect runtime capture and restore preview/stopped state.


Snowfall verification completed: full freeze PlayMode flow passed1/1, job `ed9f4739f96a4e72b6efa41478cc2642`. The sustained-motion check first failed against the original edge-drift implementation: only2of16visible flakes moved downward (job `3db84eb22de04b4fb3e663b33b214e86`). Final flow verifies sustained visible snow, majority downward displacement over0.25seconds after the initial burst, timer depth/handoff, unchanged timer geometry, Settings hold/resume, repeat guard, normal clock resume, cleanup and original HUD parent/sibling restoration. A first new-curve trial was rejected for over-faded snow and corrected before final verification. Runtime screenshot reviewed: larger bright near flakes, smaller dim far flakes and lighter central distribution, using the existing Sprite only. First activation creates16additional cached Images, reused thereafter; the extra bounded trig/color/transform work is unprofiled on physical hardware. No new texture, Canvas or per-frame allocation/resource lookup. Existing Resources key, audio and asset paths remain unchanged. Convention/diff checks pass with the existing Request advisory; final Console0errors and Play Mode stopped. [Snowfall capture](Evidence/freeze-time-tool/stronger-snowfall.png) and [verification](Evidence/freeze-time-tool/snowfall-verification.json).


## Product availability: locked again — 2026-11-27
User explicitly relocks the freeze time toolbar icon. The ability and its verified visual assets remain implemented, but production levels1–7display ToolLock and an uninteractable button. RequestTimeFreeze also rejects a locked button so direct event invocation cannot activate it. Existing full-effect tests deliberately unlock their own disposable test fixture and restore the purple source Sprite; they do not change the product default. See shop-coins.md for the combined visibility/relock task and current verification.


Relock verification completed: the seven-level storage/tool/Settings/replay test now asserts every tool is locked and direct freeze event invocation leaves FreezeSecondsRemaining at0. A reset regression exposed an unconditional button re-enable; cached `freezeToolUnlocked` now preserves the bound product availability through thaw, StartRound, disable and cleanup. The original full freeze regression sets availability and purple art only in its disposable test fixture and passes. Final affected suite5/5passed, job `bca2225e9887416c80add9a9eb846ecd`; see [combined evidence](Evidence/shop-coin-only/verification.json). No freeze artwork, timing, snowfall or timer layering was removed or redesigned.

## Locked tool English notice — 2026-11-28

Clicking any of the four locked gameplay toolbar tools shows the existing nonblocking Toasts/Hint for2.7seconds: `Unlocks after Level 20`. Repeated clicks reuse the same hint and refresh its lifetime. All tools retain ToolLock art and disabled ability Buttons; the freeze effect cannot start. A pointer-only locked control callback observes existing active-gameplay, HUD, pinch, modal, loading and application gates. Reuse existing scene/view lifetime, Hint geometry, layer and raycast-disabled Graphics; no new prefab, Canvas, Resources key, purchase, save change or implemented future unlock policy. Existing test-only freeze enablement remains valid. Verify actual EventSystem clicks, all four tools, hint timeout/reuse and modal suppression; retain existing ten-level lock and freeze lifecycle checks.

## Follow-up local verification — 2026-11-28

[Shared verification](Evidence/release101-followup/verification.json). Final EditMode191/191; startup PlayMode5/5 including slow first frame, real Skip pointer, no-charge startup, Home return, failure/retry and teardown. The prior combined run passed10/10 covering Shop and locked tools across levels1/2/10, all-level lock state and freeze lifecycle. After adding Skip, Shop/tool cases again passed; the initial Skip fixture checked before Unity Start, corrected to await Start and the whole startup suite reran5/5. Native Release iOS arm64 compilation succeeded unsigned. Validator passed with the existing Request ownership advisory. Two portrait Skip screenshots inspected; no added Canvas. Startup prefab updated through Editor API; builder retains Skip; no Inspector task. Local verification does not establish physical iPhone cold launch or actual App Store sandbox behavior. No real payment, signed IPA or upload.

## Freeze button unlocked — 2026-11-30

The user requested that the freeze-time button be unlocked. The existing HUD builder enables the third slot at every level using the existing Tool2 sprite and BindFreezeTool callback. The same round, clock, modal and gesture rules apply. Thaw and replay restore the button to its available state. The other lock notices retain their existing Toasts host and 2.7-second lifetime. No asset, scene, Canvas, resource key, save state or Inspector binding is added. Verification exercises the existing actual HUD pointer tests with production availability and no fixture override.

Local verification passed in Unity. The all-level toolbar/replay and remaining lock notice tests passed in job `9c2b1bf845a94d53bcb123bbfcd797cb`. The freeze lifecycle test in that run did not activate while the editor was unfocused. The foreground rerun passed in job `f72f88a3ec734bedb12d3813985cde46`, including the actual HUD pointer, icon, clock hold, snowfall, thaw, and repeated use.

## Airborne shake, growing frost and60-second hold — 2026-11-30
Approved: maintain current1.4s launch with .32–.75s airborne pause, add envelope-controlled3.5Hz,±3.5° slow shake and small position/scale tremble, settling before the existing flight. At arrival retain icon overlay handoff and HUD depth. Replace .15s global-only fade with .7s feathered reveal growing inward from physical viewport edges/corners. Spatial color/alpha gradient: pale white rim → ice-blue body → transparent inward boundary, clear center. Preserve original cracked PNG and snowfall. Hold60seconds after arrival (was10); launch remains protected in addition to60s. Preserve settings/background/tool suspension, countdown resume and cleanup. Implement reveal in cached UI geometry, no new image or extra Canvas; shader-free custom Image uses existing Sprite and built-in UI material. Verify geometry progression/gradient, launch shake, one-minute boundary, real HUD pause/thaw and screenshot stages.


Implementation and verification — growing frost and60-second freeze:
- `Systems/Levels/LevelSystem.Freeze.cs` now holds60seconds after the existing1.4-second launch. `FreezeTimePresentation` adds .32–.75s airborne rocking at3.5Hz,±3.5°, small horizontal motion, .6px vertical tremble and1% scale variation; envelope settles before flight. This incorporates the user's feedback that the first10Hz shake was too fast.
- New `ViewControllers/Levels/FreezeFrostGraphic.cs` subclasses Image, preserving the original Sprite, built-in UI material and mask/stencil behavior. A bounded tessellated mesh uses physical distance from viewport edges to feather an inward reveal over .7s, with pale rim → ice-blue → transparent gradient. Center alpha stays0; original cracked art, timer geometry/depth and snow are retained. Reveal stops dirtying vertices at1; no per-frame asset/dependency lookup, new shader, material, texture, Canvas or Inspector work. The inherited color carries existing thaw fade. Mesh is bounded below UI vertex limits; device GPU/frame-time is not measured.
- Final full EditMode245/245 passed, job `1e451c42ab034af1ae6ca6a7e68dc487` (8.71s). Initial focused3-case RED job `bd38632fe0774f48b79f215d8ff85d23` failed for missing hold jitter, simultaneous edge/inner opacity and old10-second duration. Low-frequency feedback regression first saw7sign changes (`c599cf000f474a1d80bd203f33864740`); final test permits at most3across the hold interval and passes. Mesh assertions cover earlier outside reveal, later inner opacity, pale/blue tint difference and transparent center. Fake-clock test crosses the61.4-second total and charges only its remainder, including inactive/reset behavior.
- Final PlayMode4/4 passed, job `045d32a665f04696a93494f267eb697f` (77.17s): actual one-minute freeze, snowfall, Settings hold/resume, actual render depth/icon handoff, countdown resume, replay/disable cleanup and freeze suspension with fan/magnet/swap. First combined run was3/4 (`2627febde4dc42d18b89a3850559024c`): existing fixed wall-clock wait ended before thaw's final animation frames. Replaced it with condition-based polling of real effect completion plus explicit zero remaining hold; final full-minute flow passes.
- Independent read-only scoped review against task-start tar found no actionable issue in geometry/UV, mask/material, bounded rebuild work, hold lifecycle or cancellation. Original Sprite remains referenced; native prefabs/scenes unchanged. Foundation validator passes with existing MenuNavigationSystem.Request ownership advisory; scoped diff whitespace check passes. Unity compiles successfully. The pre-existing Unity test-framework1.1.33 PlaymodeLauncher.BackgroundWatcher exit null-reference may appear in Editor logs; no gameplay exception was reported.
- [Airborne clock](Evidence/freeze-time-tool/growth-sixty-second/flight.png), [growing ice](Evidence/freeze-time-tool/growth-sixty-second/growing.png), [settled ice](Evidence/freeze-time-tool/growth-sixty-second/frozen.png) inspected at the unchanged current portrait viewport. [Verification](Evidence/freeze-time-tool/growth-sixty-second/verification.json). No device build/export/upload, progress reset or economy change. Physical iPhone performance remains unverified.
