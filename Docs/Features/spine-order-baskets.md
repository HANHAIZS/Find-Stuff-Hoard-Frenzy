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
