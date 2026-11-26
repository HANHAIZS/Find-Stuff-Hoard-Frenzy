---
id: spine-order-baskets
title: Compatible Spine order baskets
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---
# Compatible Spine order baskets

## Goal
Run the supplied original basket animations with the compatible runtime in the existing level HUD.

## User-visible behavior
Use the user-supplied spine-unity-3.8-2021-11-10.zip to render the original left/middle/right 3.8.75 basket exports in levels 1–7. Preserve the blue appearance, labels, counts, pickup destinations, unlocked storage and existing settings/input behavior. No editor activation or re-export is involved.

## Out of scope
Editor activation, re-export, tool abilities, model/save/economy changes and unrelated UI revisions.

## Ownership and architecture
Replace the existing embedded com.esotericsoftware.spine.spine-unity runtime with the supplied package, retaining its package identity and original license. Keep a recoverable backup outside the project; never install a duplicate runtime in Assets. Original JSON/atlas/PNG bytes stay unchanged under Assets/Art/Spine/OrderBaskets. Native Editor APIs create SkeletonData, atlas, materials and the Resources art template at Prefabs/UI/SpineOrderBaskets.

FirstLevelView owns three decorative SkeletonGraphic instances under the existing order transforms, loads the template once while building the HUD and caches references. A presentation helper filters the embedded room/reference layers, uses the blue body attachment on the right basket and fits each main body to the existing HUD geometry. It does not mutate the shared SkeletonData. Existing static basket/arm art remains the fallback on missing resources or invalid data. No additional Canvas, per-frame resource/dependency lookup, save schema or gameplay rule changes.

Play luo on start/replay, wupin when an item arrives, and qi followed by luo on completed orders. Only the animated path replaces the existing whole-box landing squash. Scene destruction owns instance cleanup; shared imported assets remain cached by Unity. SkeletonGraphic visuals never intercept input. Existing Command/System boundaries retain all state changes.

## Acceptance criteria
- [x] Supplied runtime compiles alone in Unity 2022.3; all three untouched exports load.
- [x] Three blue baskets render without room/reference layers; labels and tray remain usable in levels 1–7.
- [x] Entrance, receiving and completion animations update actual rendered mesh; replay resets them.
- [x] Missing/invalid template preserves static art without a blank HUD.
- [x] Focused runtime/regression checks, portrait screenshots, console and project conventions recorded.

## Initial evidence
Standalone supplied spine-csharp probe successfully sampled all39 skin × animation combinations at31 time steps each, checking finite bone positions. This proves parsing/pose compatibility only. Evidence: /Users/zhangshuai/Documents/ChatGPT/Hunt/UserSpine38/compatibility-result.txt. Subsequent native Unity tests and captures below verify rendering and integration.

## Verification matrix
| Boundary | Check | Result |
| --- | --- | --- |
| Runtime | All three untouched exports and supplied runtime | Native asset readback: original3.8.75 version,3 animations each,3 data/atlas/material references,0 extra Canvases; supplied runtime files and9 source files match SHA256 audit |
| Presentation | All seven scenes, actual mesh movement, filters, replay, fallback | SpineBasketPlayModeTests3/3 passed; all9 side/animation combinations move mesh vertices in each of7 scenes; arrival/completion hooks and replay checked |
| Layout | Two portrait sizes and animation frames | 720×1560 and1080×1920 rendered/inspected; GIF made from6 real receiving frames. Initial capture exposed Canvas100PPU magnification; corrected fitting and added displayed-width regression |
| Regression | Storage/settings and project conventions | Full PlayMode56/56 job ef3559046a7e488eb4496da97b87c9f3; full EditMode65/65 job20d3223f1222415ba891f0eee3af5037; Python validator0 warnings; console0 errors |

## Definition of Done
- [x] Acceptance criteria and native asset readback recorded.
- [x] Compile, runtime checks and project conventions pass.
- [x] Evidence, performance and device limitations reported.

## Changed files, evidence and limits
Embedded runtime: Packages/com.esotericsoftware.spine.spine-unity (supplied files unchanged; previous package backed up outside Unity). New presentation: SpineOrderBasket.cs and FirstLevelView.Spine.cs; focused hooks in FirstLevelView.StorageHud.cs, FirstLevelView.Room.cs and FirstLevelView.cs. Native authoring: SpineOrderBasketBuilder.cs. Game/Editor/PlayMode asmdefs add the spine-unity reference. New art/data/materials live under Assets/Art/Spine/OrderBaskets and the only new prefab is Assets/Resources/Prefabs/UI/SpineOrderBaskets.prefab. All seven existing scenes use these shared view hooks; no existing scene or authored prefab was rewritten. No new Inspector assignment is required.

Evidence folder: /Users/zhangshuai/Documents/ChatGPT/Hunt/UserSpine38. Includes package/input hash audit, CPU probe, complete test job results, native readback, original-runtime backup, both portrait screenshots and baskets-receive.gif. One EditMode launch encountered the prior PlayMode transition and ran0 tests; a clean retry completed65/65. The final test totals above refer to completed runs.

Performance: one Resources template load per HUD construction, three cached SkeletonGraphic instances with normal per-frame Spine mesh updates; no new Canvas, per-frame asset lookup or QFramework dependency resolution. The original full atlases remain loaded, including unused regions, to preserve source bytes. Device/GPU profiling, mobile shader variants and cutout/gesture-area checks are unverified. This supplied build successfully runs these exports in the tested editor; it does not establish general compatibility with unrelated Spine versions.

## Approved multicolor category baskets —2026-11-26

Reuse the existing9byte-identical source files; four colors blue/red/yellow/purple on each of Left/Middle/Right. Project-owned presentation assigns random distinct visible colors per round, with a stable category map; new arrivals prefer a color unlike the departing category and the other two slots. Restart clears the map and randomizes again; colors are not saved. Independent cached skins reuse the existing normalized blue geometry and replace atlas regions, never shared SkeletonData. Right export skin names are misleading: actual atlas pixel hue audit proves blue36is RED, blue30is YELLOW, blue26is BLUE and33is PURPLE; map explicit body regions into the canonical body slot and filter reference/duplicate slots. Purple middle mesh region2can reuse normalized region geometry.

Old box keeps its color/name during qi. At queued luo start apply the next actual visual order (first queued stash transfer before the final model order), color and initial count; wait for transition completion before another automatic stash flight. End-of-order qi without replacement retires the label. Replay and cancellation discard pending transition callbacks. All sizes, HUD/input/flight destinations, source assets and game rules remain unchanged. Verification: all12position/color combinations with exact region hue and normalized body geometry, three distinct initial colors, stable category mapping, replacement timing, all7levels/replay/static fallback, and actual34-item solve/stash/victory/Continue. Physical-device/GPU profiling remains unverified.

Arrival/departure labels and badges follow the actual canonical Spine body center using a cached4-vertex buffer, retaining their authored resting anchors. No per-frame allocation or asset/dependency lookup is introduced.

Review refinements: disabling/restarting explicitly cancels pending arrival callbacks without invoking them, restores resting label anchors and then renders the current model. Transition wait reactivates an inactive receiving box and occurs before ghost creation/source hiding, preventing a frozen ghost or reliance on the recovery timeout. Repeated-category orders are not currently authored; their future color-cache conflict policy remains outside this change.

Final verification: random allocation100seeds×30categories and reset/stability EditMode check passed1/1 (job3fbfe72283124cc19a13696d6939fc60). Final focused PlayMode run passed9/9 (job962667d74b48430d9a0d0d83e28ed683):12side/color body-region/geometry combinations, actual qi→luo old/new color and moving-label timing, all7levels/replay/static fallback, three stash-flight/hidden-host/cancel paths, actual34-item solve/victory/Continue, and15iPhone11–14profile header checks plus all7levels. Initial red multicolor API check failed as expected (job33503a42412348079e78e5238313b6d3); interrupted start18a74afa3d364ab78b1628d76a35d832ran0because the user Editor was playing and is not counted. All9source files still byte-match the supplied archive. Independent read-only review cancellation/hidden-host issues were fixed and re-reviewed closed. Foundation validator passed with the existing MenuNavigationSystem ownership warning; no new compile errors. Evidence: Docs/Evidence/spine-basket-colors/verification.json. Physical-device performance remains unverified; no extra UI redesign or resource reimport.
