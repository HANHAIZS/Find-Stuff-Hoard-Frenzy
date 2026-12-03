---
id: basket-swap-tool
title: Swap a random basket and preserve partial progress
status: Verified
owner: Project
created: 2026-11-30
updated: 2026-11-30
---
# Swap a random basket and preserve partial progress

## Goal
The approved orange/cyan two-arrow tool replaces one random active incomplete basket with a different-category pending basket. A partially collected old basket keeps its progress and returns later.

## User-visible behavior
Enable toolbar slot2 with existing Tool1 art. Select uniformly among eligible active slots, then select a pending different-category order. Exchange their positions, preserving every order identity, target and collected count. Duplicate-category orders remain separate. A pending order is not currently on screen; when no alternative exists, show a short notice and leave state unchanged. New basket receives matching stash items via the existing flow. No items are created, restored to the board or discarded. No charge/inventory/cooldown is added.

Charge .2s, fly to selected box .35s, orange/cyan arcs rotate around it, old box rises and replacement descends with existing Spine qi/luo (static fallback supported), then soft glow/sparkle settles. Approximately2s plus chained stash transitions. Preserve partial progress display until departure. Tool and scene inputs pause during presentation, clock and existing freeze duration hold. Settings/developer/background suspend animation. Other tools cannot overlap. Disable/restart/navigation cancels uncommitted plans; committed swaps remain a single change and presentation reconciles from model.

## Out of scope
Billing, save schema, inventory, unrelated UI/startup, export/TestFlight and Blender.

## Ownership and architecture
- Commands: Begin/Complete/CancelBasketSwapCommand are the only mutation entrypoints.
- Model: BasketSwapPlan immutable reservation; LevelModel owns pending order indices and per-order progress, round-local SwapActive.
- System: LevelSystem.BasketSwap owns eligible selection, whole-plan validation, exchange, stash refill and hold. Existing regular order advance consumes the pending queue, preserving legacy order before swaps.
- ViewController: FirstLevelView.BasketSwap handles HUD, Effects and lifetime; existing Spine/static transition and stash pipeline reused. No Foundation changes.

## State and persistence
Round-only order queue/progress keyed by original order index, so duplicate categories never merge. Reset rebuilds original queue and clears hold/plan/progress. No persistent save version changes. Stale/double commits rejected. Validate original definition, order references, queue identity and counts before mutation. Cancellation is a no-op on items and order counts.

## UI, prefab, scene, and Inspector impact
Keep existing scenes/native assets and authored bindings. New native-authored art template `Assets/Resources/Prefabs/UI/Effects/BasketSwap.prefab`, Resources key `Prefabs/UI/Effects/BasketSwap`; direct Sprite references to generated `Assets/Sprites/UI/BasketSwap/Arc.png`, `Glow.png` and existing Magnet/Sparkle.png. First-use cache by FirstLevelView, transient images in existing Effects host, raycast disabled, no added Canvas/modal. New Editor builder uses Unity APIs/importers. Owner disable destroys transient images, restores tool/box pose and releases hold. No manual Inspector step.

## Integrations and failure behavior
No SDK/network. Missing art or no different pending category leaves gameplay untouched and reuses Toasts/Hint. Preparation/commit failure cancels and renders model state. Existing settings/loading/developer/application gates apply. Completion can trigger existing stash refill/chain and victory only through normal rules. No false full-box credit or completion sound on mere swap.

## Performance considerations
At most one candidate scan per activation, bounded queue/list allocations. Cached art, transforms and controls; no per-frame resource, architecture or scene lookups. Reuse existing Spine rendering and eight sparkle Images maximum. Physical iPhone performance remains a device check.

## Acceptance criteria
- [x] One eligible active box swaps with a different pending category; partial progress and duplicate orders preserved.
- [x] Normal play can complete all orders after repeated swaps without losing/duplicating items or targets.
- [x] Stash refill, no candidate, stale/double commits, reset, modal gates and clock/freeze hold covered.
- [x] Real slot2 pointer, animation, pauses, cancellation and both portrait layouts verified.
- [x] Transparent art imported, native prefab/readback, compilation and conventions verified.

## Verification matrix
| Boundary | Required evidence | Result |
| --- | --- | --- |
| Rules | Focused swap tests and full EditMode | 224/224 passed, including16 swap cases |
| Runtime | Actual HUD pointer, modal/disable/replay and tool coexistence | Swap5/5; magnet6/6; HUD/freeze4/4; Spine5/5 passed |
| Art | Native alpha inspection, prefab readback and two portrait captures | Two original alpha PNGs inspected; native Sprite/prefab settings read back; two captures inspected |
| Project | Compilation and Foundation validator | Compilation succeeded; validation passed with existing Request ownership advisory |

## Definition of Done
- [x] Local acceptance checks have recorded evidence.
- [x] Assets/ownership/lifecycle and device limits documented.

## Implemented files and asset ownership

New source: `Models/Levels/BasketSwapPlan.cs`, `Systems/Levels/LevelSystem.BasketSwap.cs`, three `Commands/Levels/*BasketSwapCommand.cs`, `ViewControllers/Levels/FirstLevelView.BasketSwap.cs` and `Editor/Menu/BasketSwapEffectBuilder.cs`, under `Assets/Scripts/Game`. Existing LevelModel now stores counts by original order index and advances the pending index queue; regular order sequence is unchanged until a swap. LevelSystem, Magnet and existing view HUD/Settings/clock/freeze/Spine/stash partials share mutually exclusive basket-tool gates and the nested transition driver. No existing authored scene or native prefab was edited. New template is authored by Unity Editor API and contains Arc, Glow and Sparkle Images, no Canvas, all raycast disabled. No Inspector work remains.

Final generated files: [Arc.png](../../Assets/Sprites/UI/BasketSwap/Arc.png), [Glow.png](../../Assets/Sprites/UI/BasketSwap/Glow.png). Both generated using built-in image_gen with transparent_background=true; full prompts, hashes and native source alpha counts are in [generation provenance](Evidence/basket-swap-tool/generated-assets.json). Original1536×1024 PNGs preserved; Unity imports each as512×341 Sprite Single FullRect, uncompressed, alpha transparency, no mips, NPOT None. Sparkle directly reuses existing magnet Sprite. The original Tool1/Arrows Sprite remains the flying icon and toolbar artwork.

## Verification — 2026-11-30

- Final full EditMode job `7159ce7753364ca8a428122626f0cb67`:224/224 passed,7.77s. Initial16 swap rules failed for missing BeginBasketSwapCommand in job `ec8c2d6a2f484d3fbb0b31f26891d02f`, before implementation. Rules verify uniform eligible slot selection, distinct duplicate pending orders, both partial counts on repeated swap-back, eventual normal victory with no recreated objects, existing stash chain, no alternatives, whole-plan validation, replay/stale/double commit, modal and magnet exclusion, countdown/freeze hold and inactive-host resume.
- Actual swap PlayMode job `b6ed7af644e1468ca9a71c5a53c08a1c`:5/5 passed,26.22s. Actual pointer at levels1/2/10 changes one order without item mutation; repeated click rejects; Settings/background suspend both phases and Spine time; disable before commit restores previous order; static fallback restores pose after interruption and can run again; missing art leaves state untouched; existing freeze duration resumes. Initial actual button case failed while Tool2 was still locked (job `24a364558a3a4fcd95058b8c9e872a39`).
- Broader existing regression job `dc43b4049d7b404ba5226a7598d28c60`:14/15 passed. Magnet6/6 and Spine5/5 passed; `ExtraStoragePlayModeTests.AllLevelsHaveOpenStorageAvailableFreezeAndWorkingSettings` retained an obsolete locked-button tint/click assertion for Tool2, now intentionally unlocked. Updated this fixture to check only Tool1 as locked and check swap after replay. Final complete ExtraStorage suite job `e505526d00ae4888875c13c033079fb5`:4/4 passed,49.35s, including all ten levels, replay, remaining lock notice and full freeze lifecycle. Across the final scoped suites,20 distinct PlayMode cases passed.
- [720×1560 capture](Evidence/basket-swap-tool/swap-720x1560.png) and [1080×1920 capture](Evidence/basket-swap-tool/swap-1080x1920.png) inspected: supplied arrow art visible, orange/cyan arcs follow the selected box; original layout and other basket labels remain recognizable. Native prefab/importer readback matches source ownership. Existing Game View resolution restored after scoped tests; PlayMode stopped.
- Independent read-only review compared changed existing scripts to the task-start tar backup and checked queue identity/progress, stale/double commits, cancellation, stash chain and Spine/static pause paths; no actionable findings. Scope whitespace check passes. QFramework dependency lookups occur only in command setup. Foundation validator passes with its pre-existing `MenuNavigationSystem.Request` ownership advisory.

The Unity test-framework1.1.33 `PlaymodeLauncher.BackgroundWatcher.OnPlayModeStateChanged` still emits its pre-existing Editor-only null-reference when returning from PlayMode. Completed test results above are unaffected; this package exception was not changed. Unity reports scriptCompilationFailed=false. No gameplay exception was reported in these runs.

Physical iPhone frame time/memory, TestFlight installation and device interaction remain unverified. No export/build/upload was requested or performed. No save, wallet or energy reset was made.

## Central reveal and target scan — 2026-11-30
Approved sequence: toolbar arrows fly to viewport center .35s, enlarge/bounce and pause .15s; one orange/cyan scan over the3visible baskets .3s, lock the reserved slot; shrink/fly to selected basket .3s, then old box rises and replacement descends with existing motion .7s+, settle/fade .2s. Reuse existing Arc/Glow/Sparkle; no new raster/native assets. Preserve original plan, random rule, per-order counts, stash transfer chain, clock/freeze and modal/background/disable/reset gates. Verify central charge, no early commit, single target lock, real pointer, static/Spine replacement, lifecycle and both portrait captures.

Central scan implementation verified: `FirstLevelView.BasketSwap` caches physical viewport center, basket points and active flags once per activation. Arrows fly to center .35s, hold through .5s, show one .5–.8s row sweep, retain glow only on the reserved slot, then fly to the target .8–1.1s. Order commit occurs only at1.1s, followed by existing Spine/static replacement; glow/arcs/sparks fade1.8–2.0s, then existing stash transitions finish. Four added noninteractive Images (one scan and3basket glows) reuse existing art; no new sprite, Canvas, prefab, native asset or Inspector change. No model/System/Command/queue/progress change. Animation uses cached references and numeric sampling, with no per-frame resource/architecture lookup.

Final full EditMode245/245 passed, job `d080598f4a67482c87d388af567318b8` (8.42s). Final Swap PlayMode6/6 passed, job `ef131c90c499429abafa3bc77f5f0111` (29.25s): new central/scan/lock/staged-commit check plus actual pointers on1/2/10, Settings/background pause before and after commit, precommit disable, static fallback restoration/reuse, missing art, current60-second freeze hold coexistence and two portrait bounds. New stage test first failed against the old direct-to-box path, job `1ae6878564124ce7821e6c3d225aaef6`. Independent read-only comparison with task-start tar found no concrete newly introduced bug. Unity compilation succeeded; console readback0errors; convention validator passes with the existing Request ownership advisory. Resolution fixture restores original selection; PlayMode stopped.

[Central720×1560](Evidence/basket-swap-tool/center-scan/central-720x1560.png), [target720×1560](Evidence/basket-swap-tool/center-scan/swap-720x1560.png) and [target1080×1920](Evidence/basket-swap-tool/center-scan/swap-1080x1920.png) inspected. [Verification](Evidence/basket-swap-tool/center-scan/verification.json). Physical iPhone performance remains unverified. No build/export/upload, save reset or economy change.

## Slow central rotation and centered arrows — 2026-11-30
User requests large arrows rotate slowly during central display, then gradually return to normal size and normal speed after selection. Use45°/s centrally, smooth acceleration to180°/s during .8–1.1s flight; preserve angular continuity. Arrow, arc and main glow share one center throughout. Keep stage timing, basket selection highlights and all transaction/lifecycle rules. Reuse current assets and verify speed/size transition, center alignment and portrait views.

Slow rotation revision verified: final Swap PlayMode7/7 passed, job `c86d1702772e4f429dc8afef02343716` (33.61s). New test first failed at zero central rotation (`31db311255074a1c8280114c91473654`). Final assertions verify central45°/s vs normal180°/s, large central scale settling to1, and exact arrow/arc/glow center alignment at central, flight and exchange samples. Angle is integrated across the .3s acceleration interval to avoid phase jumps. Circle scale also transitions smoothly; common destination bounds and circle size were adjusted after screenshot review to avoid the observed top-edge crop. Both portrait captures inspected: [central](Evidence/basket-swap-tool/slow-centered-rotation/central-720x1560.png), [target720](Evidence/basket-swap-tool/slow-centered-rotation/swap-720x1560.png), [target1080](Evidence/basket-swap-tool/slow-centered-rotation/swap-1080x1920.png). Existing target selection, commit, clock, pause, static/Spine and progress behavior pass in the same suite. No new assets, native prefab or Inspector changes.

Initial test launch found Unity already in PlayMode; compilation while playing had left stale scene references (`TickCountdown`, `FitBottomHud` null-reference logs). Stopped that session and ran tests through fresh scene loads; gameplay null-references did not recur. The previously recorded Unity test-framework PlaymodeLauncher exit exception appeared after a successful test run and was not changed. Compilation succeeds, PlayMode is stopped and Foundation validator passes with the existing Request ownership advisory. [Evidence](Evidence/basket-swap-tool/slow-centered-rotation/verification.json). Physical iPhone performance remains unverified.
