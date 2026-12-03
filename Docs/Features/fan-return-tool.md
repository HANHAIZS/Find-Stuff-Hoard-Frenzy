---
id: fan-return-tool
title: Fan returns up to three newest stash items to their original poses
status: Verified
owner: Project
created: 2026-11-30
updated: 2026-11-30
---
# Fan returns up to three newest stash items to their original poses

## Goal
Return recent stash items through the approved fan sequence.

## User-visible behavior
Enable the first HUD tool with the supplied red/white Fan artwork. Return the newest min(3, stash.Count) real instances to the board. One or two items are allowed; an empty stash still plays a fan activation and returns zero. Preserve all older stash items, order identities/counts and original placement data. Return destination retains original position, angle, nonuniform scale, mirrors and occlusion; offscreen destinations use an edge exit without panning the camera. Restored covered items remain covered.

Fan flies from toolbar to viewport center in .4s, briefly enlarges with accelerating white blades, expands a soft transparent cyan ring and curved wind connection to the stash, then lifts selected items upward before curving them back to original poses. Launch starts after .95s; up to3flights stagger .12s. Wind fades and fan shrinks back to its toolbar button. An empty stash plays a shorter central charge/blow. Commit once all flights reach their endpoints; precommit cancellation restores stash visuals. Countdown/freeze pause; Settings/developer/background suspend presentation; repeated/other tools stay gated. No cost or inventory added.

## Out of scope
Changing orders, revivals/full-stash failure policy, save schema, prices, startup fixes, builds/uploads, Blender and unrelated layout.

## Ownership and architecture
- Begin/Complete/CancelFanReturnCommand route mutation to LevelSystem.Fan.
- FanReturnPlan stores immutable definition and complete stash snapshot plus newest selected indices. LevelModel owns transient FanActive; LevelSystem selects/validates and restores actual indices atomically. No order credit, refill or victory during return.
- FirstLevelView.Fan owns source visuals, fan rotation, wind, item ghosts and lifecycle. Existing tool presentation gates extend to all three active ability presentations; freeze remains independently usable between them.
- Editor FanEffectBuilder authors/imports the new art template through Unity APIs. No Foundation changes.

## State and persistence
Round-only reservation and hold, reset retires it. Entire stash sequence and each source's board absence are validated before any restoration. Zero-item plans are valid. Reject stale/double completion and simultaneous magnet/swap. Cancel cannot alter a later reservation. Save schema, wallet, energy and per-order progress unchanged.

## UI, prefab, scene, and Inspector impact
New Sprite art under `Assets/Sprites/UI/Fan/`: Wind.png, Swirl.png and reference-derived FanBody.png/Blade.png. Original Fan.png remains toolbar source. Native-authored `Assets/Resources/Prefabs/UI/Effects/Fan.prefab`, configurable Resources key `Prefabs/UI/Effects/Fan`, directly references these Sprites. First-use Sprite caching in view, noninteractive activation Images/ghosts under existing Effects host, no Canvas/modal. Existing scene hierarchy and native assets retained. Restore source icons/board/shadows on commit/cancel, destroy transient objects on completion/disable/restart/navigation. No manual Inspector work.

## Integrations and failure behavior
No SDK/network. Missing template or failed preparation leaves gameplay untouched and uses existing Toasts/Hint. Modal/loading/developer/application gates apply. Failed commit cancels reservation and renders real state. Normal input remains blocked until presentation cleanup. All four tools become available; obsolete locked-tool callbacks are removed from current HUD construction. Existing revival logic is unaffected.

## Performance
One bounded stash snapshot and at most three item ghosts/tails per activation, cached sprites and transforms. No per-frame scene/resource/architecture queries. First-use asset and Editor/device memory/frame-time limits reported with evidence.

## Acceptance criteria
- [x] Exact newest0/1/2/3-of-many instances restored; older stash and all order counts retained.
- [x] Original pose, covered/offscreen return and later collection work without duplication.
- [x] Cancellation/reset/stale/double commit and tool exclusion validated.
- [x] Actual button, empty activation, animation, modal/background/freeze hold and cleanup pass.
- [x] Transparent generated sprites, native prefab, two portrait captures, compile and convention checks verified.

## Verification matrix
| Boundary | Check | Result |
| --- | --- | --- |
| Rules | Focused fan tests and full EditMode | 242/242 passed, including18 fan cases |
| Runtime | Actual pointer,0/1/2/3 flights, lifecycle, holds and coexistence | 22/22 scoped PlayMode passed, including7 fan cases |
| Art | Alpha/importer/prefab readback and portrait captures | Four alpha PNGs and native Sprite/template settings checked;720×1560 and1080×1920 captures inspected |
| Project | Compile, validator, dependency/whitespace review | Compilation and validator passed; existing Request ownership advisory; scoped source review completed |

## Definition of Done
- [x] Required local checks recorded and ownership documented.
- [x] Performance/device limits and any Inspector work reported.

## Source and resources
New source under `Assets/Scripts/Game`: `Models/Levels/FanReturnPlan.cs`, `Systems/Levels/LevelSystem.Fan.cs`, `Commands/Levels/BeginFanReturnCommand.cs`, `CompleteFanReturnCommand.cs`, `CancelFanReturnCommand.cs`, `ViewControllers/Levels/FirstLevelView.Fan.cs`, and `Editor/Menu/FanEffectBuilder.cs`. Existing model/reset/clock, magnet/swap exclusion, FirstLevelView restart/disable and HUD partials extend the current owners. No scene or existing authored native asset changed. No manual Inspector work remains.

Built-in image_gen created the original transparent Wind and Swirl PNGs and reference-derived body/rotor layers. Full prompts, hashes, source paths and native alpha counts are saved in [generation provenance](Evidence/fan-return-tool/generated-assets.json). Final files: [Wind](../../Assets/Sprites/UI/Fan/Wind.png), [Swirl](../../Assets/Sprites/UI/Fan/Swirl.png), [FanBody](../../Assets/Sprites/UI/Fan/FanBody.png), [Blade](../../Assets/Sprites/UI/Fan/Blade.png). Existing original Fan Sprite remains toolbar artwork. Unity API authored Fan.prefab with four noninteractive Image references and no Canvas. All imports Sprite Single FullRect, alpha transparency, no mipmaps, uncompressed; Wind max512 (512×256), other three max256 (Swirl256×171, FanBody198×256, Blade256×244).

## Local verification — 2026-11-30
- Final full EditMode job `a69cf4d8b30546f196666ba96b8f78af`:242/242 passed,9.09s. Initial fan18/18failed for missing command before implementation, job `e53f610eab9c4436b3348df235b26e2a`. Rules cover zero, one, two, three-of-five/seven, older stash preservation, original geometry/coverage, recollection/win without duplicate credit, whole-source validation, stale/reset/cancel, tool exclusion and clock/freeze/modal hold. An intermediate test compile exposed direct access to the internal BoardGeometry type; corrected fixture access without widening production visibility.
- Final scoped PlayMode job `6e3213ff76754d65b7c582cb0e3bfe09`:22/22 passed,126.49s (Fan7, Swap5, Magnet6, ExtraStorage4). Real HUD pointers exercise levels1/2/10, zero and limited item count, separate blade rotation with stable body, unchanged board positions/scales/rotations and order counts. Modal/background holds, disable/reuse, missing-art retry, freeze coexistence, screen-edge return/no camera movement, forced terminal frame and all-level HUD/replay pass.
- Lifecycle regression first failed in `879eab90547440f199fe63237a2e3270`:1/2 passed; a terminal round status left the fan waiting indefinitely. The animation now cancels and restores model visuals when readiness/definition/status changes. Final7-case suite passes. The companion cancel-after-first-landing check confirms previewing true board sibling order never commits early or duplicates an item after cancellation.
- [720×1560](Evidence/fan-return-tool/fan-720x1560.png) and [1080×1920](Evidence/fan-return-tool/fan-1080x1920.png) inspected; both show fan, soft gust and staggered return tails. Resolution tests restore the original GameView index. Native template/importer readback confirms four sprites, no Canvas and raycastTarget=false. Compilation succeeded and console returned0errors at final verification. Previous work recorded the Unity test-framework1.1.33 BackgroundWatcher exit exception; it was not observed in this final readback and no package changes were made.
- Foundation validator passes with the existing `MenuNavigationSystem.Request` ownership advisory. Scoped diff whitespace check passes. Dependency lookups are limited to Command setup. No per-frame resource/architecture/scene queries; activation owns at most3ghosts,3tails,3gusts and2fan art Images. First-use texture allocation is bounded by the import sizes; physical-device memory/frame-time is not measured.

Physical iPhone/TestFlight behavior remains unverified. No build/export/upload, save reset, wallet or energy change was performed. Scoped source review compared existing files to the task-start backup, inspected immutable source validation, model-only mutation, original renderer restoration and lifecycle gates, and found no remaining issue in the checked boundary. Independent reviewer dispatch did not return a code review, so no independent-review result is claimed.

Task-start recovery snapshot: `/Users/zhangshuai/Documents/ChatGPT/Hunt/Handoffs/before-fan-tool-20261130-115932.tar.gz`. New script, prefab and PNG meta files are present. Only transient FanActive/reset state was added to LevelModel. The final local verification report is [verification.json](Evidence/fan-return-tool/verification.json).

## Upward airflow revision — 2026-11-30
Latest user correction supersedes the earlier proposal: keep the existing fan position, size, rotation and item flight paths. Change only cyan/white gust placement/orientation/motion: flow from below the selected tray slots upward toward the current fan region. Reuse existing transparent Sprite; no new images, native prefab or Inspector changes. Verify upward direction and displacement, unchanged fan hover, existing lifecycle and both portrait captures.

Upward-only revision verified: PlayMode job `3467ffa5b58745108d025ac70d1f0cfe` passed8/8 (30.30s), including the new upward orientation/displacement and unchanged hover check plus the existing0/1/2/3 return, modal/background/disable, freeze, missing-art, terminal and cancellation flows. The new check first failed against downward gusts, job `818c6f335af04c7abef639bf9134daa3`. Both portrait screenshots inspected: [720×1560](Evidence/fan-return-tool/upward-airflow/fan-720x1560.png), [1080×1920](Evidence/fan-return-tool/upward-airflow/fan-1080x1920.png). A source comparison against task-start `Handoffs/fan-upward-before/FirstLevelView.Fan.cs` confirms all production code outside the wind sampling loop is unchanged, including fan geometry and item paths. Existing PNGs reused without regeneration or importer/prefab edits. Wind packets move monotonically upward per pass, widen, then fade at the pass boundary. Compilation and Foundation validation passed (existing Request ownership advisory). The known Unity test-framework1.1.33 PlaymodeLauncher exit exception was observed after the successful run; no gameplay exception was reported. Physical iPhone performance remains unverified. [Revision evidence](Evidence/fan-return-tool/upward-airflow/verification.json).

## Center-stage wind field revision — 2026-11-30
User approved a new sequence superseding prior position preservation: fly from toolbar to viewport center .4s, enlarge/bounce briefly while blades accelerate .25s, cyan ring expands and wind connects to stash .3s, then up to3 selected items lift upward and fan out to original board poses .85s staggered .12s. Wind fades and fan shrinks back to its button .25s. Empty stash plays a shorter central charge/blow. Preserve all item transactions, timers and pause/cancel rules. New transparent ring Sprite `Assets/Sprites/UI/Fan/Ring.png`, direct reference from existing Resources Fan template; native Editor builder retains new binding. Cache all art; no new Canvas. Validate central placement and stage order, rising item displacement, ring/connection visibility, return/cleanup and two portrait views.

Central sequence verified: final full EditMode242/242 passed (job `a98c5bbc3c574fdd983c24a800f40368`,8.32s); focused Fan PlayMode9/9 passed (job `1c5a0c7d65dc43118105345e29fb8c28`,33.21s). New staged test first failed at center placement before implementation (job `1ace6c55c232470b8ef981b35552f009`). Final tests assert viewport center after .4s, enlarged hero pose/ring, no early item launch, positive upward displacement, toolbar return, all earlier transaction/lifecycle/hold checks and two viewport bounds. Existing landing-preview test now samples1.85s to match the delayed launch. [720×1560](Evidence/fan-return-tool/center-wind-field/fan-720x1560.png) and [1080×1920](Evidence/fan-return-tool/center-wind-field/fan-1080x1920.png) inspected. Console returned0errors at readback, compilation succeeded, PlayMode stopped.

New [Ring.png](../../Assets/Sprites/UI/Fan/Ring.png) generated through built-in image_gen with true transparent center/background; [full prompt/hash/alpha provenance](Evidence/fan-return-tool/center-wind-field/generated-ring.json). Native Fan template now has5noninteractive Image/Sprite references, no Canvas. Builder retains Ring and imports512max; FanBody/Blade also512max for enlarged center presentation; Swirl remains256. No manual Inspector work. Runtime adds1ring and6low-opacity curved connector Images, all cached/noninteractive; no per-frame resource or architecture query. Round data, orders and return Commands are unchanged. Foundation validator passes with the existing Request ownership advisory. [Verification record](Evidence/fan-return-tool/center-wind-field/verification.json). Physical iPhone performance remains unverified; no build/export/upload.
