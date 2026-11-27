---
id: level-storage-toolbar
title: Levels 1–7 storage and bottom toolbar
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-26
---
# Levels 1–7 storage and bottom toolbar

## Goal
Replace the seven-slot tray and three order baskets, add the supplied bottom toolbar and remove storage unlocking in levels 1–7.

## User-visible behavior
Three blue baskets use the left/middle/right artwork from 导出.zip. Seven tray slots and all three order slots are open on every start/replay in levels 1–7. No ad/tap unlock controls in those levels. Four supplied tools in supplied order are visual placeholders; Settings at the far right retains its existing popup. Tray sits above the bottom bar. Order category/count and pickup flight destinations remain functional. Board and background move upward together to clear the toolbar, preserving item hit geometry and panning. Levels02–07 additionally lift by up to120design units within the available playable band; Level01 has no additional lift, while base clearance follows the adaptive tray.

## Out of scope
Spine animation playback until a compatible re-export exists; tool abilities, economy, new timers, changes outside levels 1–7. User subsequently authorized installation/testing of the official 3.8 runtime, which is now included in this feature scope.

## Ownership and architecture
StartLevelCommand continues through LevelSystem; the system opens maximum storage only for level numbers 1–7. FirstLevelView presentation partial owns the new HUD and caches its Resources prefab once at build. PortraitScale owns safe-area positioning and synchronized board/background shift. No Foundation package change or new architecture.

## UI, prefab, scene, and Inspector impact
New Resources prefab Prefabs/UI/LevelStorageHud holds direct Sprite references under Assets/Sprites/UI/LevelStorage; FirstLevelView instances render under existing HUD Canvas. Existing settings gear retains its HUD parent and is positioned in the rightmost toolbar column. Its expanded rail remains above the screen bottom so Close remains fully visible. Existing scene bindings retained, no scene text editing. Extract only atlas regions for the three blue baskets, excluding the embedded room background and stray skin layers. Native Editor builder authors prefab and imports Sprite files. Missing HUD resource produces a diagnostic and preserves legacy presentation. Owner scene destruction releases instances; no global unload.

The Resources prefab is an art-reference template read once at build; FirstLevelView creates the live controls from these references. Original atlas PNGs are retained under Assets/Art/DesignImports/LevelStorage for reproducible crops. The cropped common mechanical arm and three basket bodies are static art; existing project landing feedback remains.

Official Spine 3.8 installed as embedded Packages/com.esotericsoftware.spine.spine-unity, upstream commit 8b4844bd4b193ba9e54487ed397a777993cbad56, with C# sources under Runtime/spine-csharp and original license retained. Both runtime/editor assemblies compile in Unity 2022.3. Each original JSON was passed to the official SkeletonJson.ReadSkeletonData; all three return Unsupported skeleton data, please export with a newer version of Spine. No version spoofing or changes to official loader checks.

User then requested a genuine newer-editor re-export. No Spine editor executable was found in /Applications, ~/Applications or the searched application-support files; archive has no .spine source project. Runtime cannot perform editor re-export. This follow-up remains blocked on an available activated Spine editor; the user was asked for its path. UI development and verification continue independently.

Subsequent user decision: no editor license is held; after checking the official editor/trial constraints, the user explicitly deferred this Spine task. Do not continue activation/export work without a new request. Official 3.8 package remains installed and compiled; gameplay currently uses only static crops and the existing project landing feedback.

Final layout steering: the user permits button cropping and supplied a close-up with circular controls protruding above the blue bar. Toolbar is width-fitted to the safe region, centered 16 units above its bottom with height112, so the background extends below the viewport; button centers and settings are48 units above the safe bottom with a small intentional lower crop. Tray center is176 units above the bottom, scaled to safe width minus64. Four tools retain the supplied initial order Fan, Arrows, Freeze, Magnet. Board/background use the minimum upward shift (at least80 canvas units) derived from the lowest item-top outline and tray top with24 canvas-unit clearance; placement/outline data is unchanged.

## State and persistence
No save schema change. Maximum capacities are applied during command-owned level initialization; replay repeats that rule. Generic level-number-zero tests retain legacy capacities. Obsolete runtime ad controls/callbacks are removed from the new level presentation; legacy non-target levels retain their own policy.

## Acceptance criteria
- [x] All seven scenes show three supplied baskets and seven usable tray slots.
- [x] Four inert tool controls plus the existing working settings gear fit both portrait sizes with the requested intentional lower crop.
- [x] No ad unlock UI or locks in levels 1–7; capacity survives replay.
- [x] Item hit alignment, pickup destinations, settings/quit and popup gates remain usable.

## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Rules | Level 1–7 initialization/replay and seven-slot capacity tests | Full EditMode 64/64 passed, job 3a3e3bf5a1b7414ea3cf0706c1b7b001 |
| Runtime | Seven scenes, toolbar clicks, settings and pickup | Full PlayMode 47/47 passed, job 5bbb929cd8e34d59a92ac3d173ecf33b; seven-scene real pointer/replay and item-outline vertical access checks |
| Layout | 720×1560 and1080×1920 screenshots | Level1/3/7 captures at both sizes rendered and inspected; other scenes covered by runtime loop |
| Project | Compile, full EditMode/PlayMode and Python validator | 0 console errors; Python conventions pass with 0 warnings; native readback confirms all12 Sprite references and no Canvas |

## Definition of Done
- [x] Code ownership, asset lifecycle and scope documented.
- [x] Runtime/rule checks and screenshots collected.
- [x] Compilation/conventions and regression results reported.
- [x] Spine animation and real-device limits explicitly reported.

## Official 4.x compatibility follow-up — 2026-11-20
At the user's renewed request to try official4.0+, downloaded upstream4.0 (425ce416bb218b28caeec47b317aa57cd7140375) and4.2 (5cb78e77d3711ddcd80c7bd043bb11cf70fcc88c), including Unity plugin and C# core, to /Users/zhangshuai/Documents/ChatGPT/Hunt/Spine4Compatibility. Compiled both unchanged C# runtimes with Unity's Mono and loaded all three original JSON/atlas pairs. Atlas parsing succeeds in both; all six skeleton loads fail reading luo at ReadCurve with InvalidCastException. Debug stacks identify4.0 SkeletonJson.cs:1131 and4.2 SkeletonJson.cs:1281, casting the old numeric curve value to the4.x curve array. Original inputs/version tags and official code remain unchanged.

Positive control: the same4.2 repository's official Spineboy4.2.22 export loads and all11 animations run through31 sampling steps each with finite bone coordinates. This is a CPU/core compatibility probe, not Unity visual playback. Exact sources, commits, input hashes, harness and logs are in the evidence directory. Since both versions reject the provided animation data, the main project's3.8 plugin and verified static UI remain unchanged. Editor activation/re-export stays deferred.

## Evidence and limits
Current Spine status: the later user-supplied 2021-11-10 runtime successfully loads the original exports and replaces the static rendering in levels1–7. The original fallback art and HUD gameplay rules are retained. See spine-order-baskets.md for current implementation and verification; the earlier export/license blockage above is historical and does not block playback with this package.

Evidence: /Users/zhangshuai/Documents/ChatGPT/Hunt/LevelStorageUI contains source-audit.json, editmode-result.json, playmode-result.json, native-readback.json, console-errors.json, six portrait screenshots and the pre-change source backup. Four new user-supplied PNGs match source bytes exactly; tools reuse the existing matching Shop Sprites. Three basket bodies and mechanical arm are native Editor crops, excluding unrelated atlas content. No scene or existing authored prefab was rewritten.

The rule regression failed before implementation with two orders instead of three. Additional visibility regression found Level02 item9 fully covered by the tray, then passed with the outline-driven synchronized shift. A final regression caught the settings rail Close being clipped by3 pixels; only the expanded rail was restored to its previous106-unit lift, leaving intentional navigation clipping intact. Old tests asserting locked storage and old top-tray coordinates were updated to the new product requirements; no old ad-unlock test remains falsely reported as an unrelated failure.

Performance: one art-template Resources load per view build, no new Canvas or per-frame asset/dependency lookup. Outline aggregation runs once during construction; viewport/safe-area updates handle geometry and shift. Physical-device cutouts, gesture navigation and profiler timings are unverified. Static geometry checks prove each item has an outline portion above the tray, not a complete user playthrough of every item ordering. Spine re-export and activation are deferred at the user's explicit request; no compatible animation was claimed.


## Stash item alignment fix — 2026-11-21

User reported items not centered in the painted seven cells. Read-only reproduction in the active Level02 measured up to21.7339 local-unit horizontal error; both stored-item targets and animation destinations agreed with each other, but not with the art. Tray.png is1258x233 and preserveAspect draws it in604.7039x112 inside the640x112 Image rect. The old88-unit stride ignores the fitted draw area and authored cell centers. Source-cell center pixels were measured from the actual PNG, including the interior's vertical center127.5px from bottom.

Scope: center each stored item in its actual painted cell; use that same stored-item RectTransform as the pickup-flight destination, including viewport updates. Retain original tray/toolbar art, authored preserveAspect, item sizing, capacity, ordering, revive/coin behavior and board placements. No serialized scene/prefab or vendor changes.

QFramework ownership stays unchanged; this is presentation-only in the existing FirstLevelView partials. Authoring positions are cached native art coordinates; do not scan textures or load resources per frame. Native Image aspect fit maps them to the rendered tray area. Existing per-view creation/destruction owns the UI.

Regression: StashItemAlignmentPlayModeTests compares live item centers with independently measured painted PNG interiors in all seven scenes at720x1560 and1080x1920, checks world-space pickup destinations and captures a five-item Level02 tray. Red/green, compile, convention, full regression and visual evidence completed below. Temporary diagnostic files are outside Assets under /private/tmp/stash-position-fix.


Alignment regression evidence: the new test first failed with21.66796 local units of error in Level01/cell1 at720x1560. After fixing source-native center mapping and deriving the flight destination from the actual stored-item RectTransform, all seven scenes at both portrait sizes passed the independent art-pixel comparison. The seven authored X centers are123.5,292.5,460.5,628.5,796,964,1133 in the1258px source, and Y is127.5px from bottom. No texture scans or allocations were added to runtime updates. Stash-flight destinations are refreshed from live transforms during the flight. The stored Sprite size, layout sizing, original Preserve Aspect and legacy HUD fallback are unchanged.

Visual evidence: [720x1560](Evidence/stash-item-alignment/Aligned-720x1560.png), [1080x1920](Evidence/stash-item-alignment/Aligned-1080x1920.png), each showing five stored items centered in the painted cells. Complete EditMode suite passed74/74; complete PlayMode suite passed64/64, and fresh read-only review found no substantive issues.


Final alignment verification (2026-11-21): all74 EditMode and64 PlayMode tests pass, zero failures/skips. Project validator passes with0 warnings; final Unity Console error query returns0. The original read-only Level02 repro was rerun in Play Mode and its maximum horizontal error is now0.0 local units (previously21.7339). All three changed files are presentation partials: FirstLevelView.StorageHud.cs, FirstLevelView.cs, FirstLevelView.Room.cs; new regression file StashItemAlignmentPlayModeTests.cs. No scene/prefab/art/model/command data changes, texture scans in runtime, extra Canvas or new startup loads. Temporary probes remain outside Assets. Level02 Play Mode was restored for manual testing; the pre-compilation ephemeral round was restarted, not written to a scene or save.

## Non-first-level board lift —2026-11-22

User requests all level gameplay pictures except Level01 move upward while tray and tools remain at the bottom. Bounded presentation change: apply an additional120 canvas design units to the existing outline-driven Room translation for Levels02–07. Background UV and item transforms remain synchronized through the existing owner. Level01 retains its prior calculation, orders and all HUD/safe-area anchors stay unchanged. No placement, outline, model, persistence, scene, prefab or Resources changes. The120-unit magnitude is an implementation assumption stated in chat; it can be adjusted without migrating content.

PortraitScale owns the extra presentation offset; FirstLevelView passes the level selection once when building the storage layout. Refresh computes baseline plus extra lift once, including after safe-area changes; panning updates only the horizontal position/UV and cannot accumulate vertical drift. Missing modern HUD retains legacy fallback. Verify every level at720×1560 and1080×1920, first-level legacy placement, fixed bottom tray/tool/gear, UV/board correspondence before and after drag, and real pointer pickup in Levels02/07. Physical-device cutouts and GPU profiling are outside this Editor check.

Final verification for the non-first-level lift:75/75 PlayMode and84/84 EditMode passed,0 console errors and0 convention warnings. Four stable final review images were inspected; seven-scene/two-viewport positioning, fixed bottom HUD, synchronized background UV, pickup and drag checks all pass. No scene or prefab was edited. [Evidence](Evidence/level-storage-toolbar/non-first-level-lift/README.md).

## Generated bottom background extensions —2026-11-22

The extra lift exposes negative background UVs; Clamp repeats the last image row into vertical stripes. The user explicitly requests generated lower extensions for Levels02–07. Preserve each original background and item coordinates, first-level appearance,120-unit lift, bottom HUD and gameplay. Generate six independent floor/cabinet continuation textures with built-in image_gen, matching each source scene, perspective, colors and lighting, without extra interactable props.

Keep original Sprite imports and bytes unchanged. New non-Sprite art belongs under Assets/Art/Textures/Levels/BackgroundExtensions; a project UI shader samples the original for valid UVs and the continuation only below the source edge, with a short seam blend. Per-level Materials under Assets/Resources/Materials/Levels are loaded once when that level's background is built; no eager registry referencing all six, no per-frame loads or new Canvas/scene bindings. FirstLevelView presentation owns assignment; the existing PortraitScale retains UV/pan geometry. Missing materials retain the original image and report a warning. Record original hashes, prompts and output provenance. Validate local offline rendering, first-level exemption, geometry/UV preservation, actual lower-area variation, safe-area sizes and pointer/pan regressions.

Generated extension implementation: six Texture2D assets under `Assets/Art/Textures/Levels/BackgroundExtensions/Level02BottomExtension.png` through `Level07BottomExtension.png`, six first-use Resources Materials under `Materials/Levels/LevelXXBottomExtension`, shared `Assets/Art/Shaders/ExtendedLevelBackground.shader`, and `FirstLevelView.Background.cs`. Original Sprite bytes and imports remain unchanged. First-level background returns before any extension lookup. No new Canvas, scene or prefab edit. Borrowed authored materials are not cloned/destroyed; there are no per-frame resource loads or material-property updates. Each scene loads only its own extension.

The bakery continuation is a positioned outpaint: a crop of the original bottom384pixels was placed above a512pixel blank area for built-in imagegen. The final generated canvas is1590×989; only lower4/7 is rendered, equivalent to511.83source pixels. Other continuation bands are2172×724, equivalent to406.67source pixels for Level02 and480for Levels03/04/06/07. Shader clamps bilinear samples to texel centers within the selected new region, excluding the preserved positioning context. Two GPU probes verify original pixels remain red/unchanged while negative UVs use varying continuation data, and retained source-context marker pixels do not reappear. Both probes were observed failing before correction. Scene tests verify all six materials and missing-resource fallback;4/4 focused tests pass. Final verification completed:79/79 PlayMode and84/84 EditMode pass; shader/console0 errors and convention0 warnings. Fresh review found no Critical/Important issues; the optional test-capture maintenance suggestion is recorded in the evidence.

Generated background continuation verified: all six native source files are byte-identical; six generated textures/materials are integrated and six scene previews reviewed. Level01,120-unit room lift, original item geometry and fixed bottom UI are preserved. [Images, prompts and validation](Evidence/level-storage-toolbar/background-extensions/README.md).

## Adaptive bottom safe-area layout —2026-11-22

User reported an uncovered bottom strip on iPhone12Pro Simulator and requested adaptive layout. Reproduction:1170x2532 viewport, safeArea(0,102,1170,2289), toolbar bottom26.68canvas units (~43px) above physical screen bottom. The old fixed112height bar at safeBottom+16 conflates decorative viewport coverage and interactive safe-area positioning.

Use the existing HUD hierarchy/Canvas and art. PortraitScale owns responsive layout and caches its toolbar edge/tool transforms once. The background spans physical viewport width and extends from physical bottom to the safe-area button row; the five controls use equally spaced columns inside safe bounds, their full hit areas above the home-indicator zone. The tray keeps its original aspect ratio and derives its vertical position from the actual row top plus a16unit gap, including its responsive rendered height. Settings gear and close rail share the fifth-column anchor. Changes in canvas dimensions/safeArea relayout without accumulation; preserve extra120room lift for Levels02–07 relative to the new tray clearance (no additional Level01 lift). Existing item flight, English category tag, popup gating and art references remain intact.

Presentation-only: focused PortraitScale partial; no new Canvas, art, prefab/scene serialization, business model, economy, commands, or Foundation package changes. Missing storage-HUD resource retains legacy layout. No new loads/subscriptions; cache child transforms at setup, recompute only on layout/settings changes.

Acceptance: no exposed scene strip below toolbar; all five controls fully within safe area, same row/equal spacing/nonoverlap; tray above controls without overlap after dynamic inset/aspect changes; seven scenes, notched iPhone Simulator and multiple normal portraits; settings open/close and actual stash pickup still work. Tests replace obsolete fixed16/176/48 positions with behavioral safe-area/spacing checks. Verify compile, focused and full Unity regression, original iPhone12Pro screenshot, native layout bounds, conventions and review. Evidence goes under Docs/Features/Evidence/level-storage-toolbar/bottom-safe-area.

Original Toolbar.png has7transparent bottom texels inside its204px Sprite rect. Geometry alone reached the screen edge but left scene-colored pixels visible. Added a non-raycast solid-blue HUD Image directly behind the existing toolbar, matching its live viewport bounds and its bottom color(0,71,242). No source image/import changes. A rendered pixel regression was observed failing with beigeRGBA(.988,.812,.612,1) before the underlay.

The full regression caught an existing fixed550 top-input cutoff after footer reflow (one item's lower edge moved to551.41). Updated FirstLevelView.CanUseBoard to derive its upper edge from the live order-count badge bottom minus8units and its lower edge from the actual tray transform/rect. A focused pointer-boundary regression was observed failing before this change; the seven-level item-visibility test now uses real HUD bounds and checks the playable band accepts input. No model/rule/art placement changes.

Adaptive play-space refinement: some upper items reached572.59 after the taller footer, leaving too little selectable area even with a live input ceiling. Cache the maximum original item-bottom along with the minimum item-top. PortraitScale now limits the optional Levels02–07 extra lift to available space below the actual order HUD, reserving24tap units inside the input band. Bottom clearance remains authoritative, Level01 adds no extra lift, and other levels retain up to120units rather than forcing120 when it would hide items. Original item coordinates, order/tray art and panning remain unchanged. The counterfactual lift regression now checks no Level01 extra, positive up-to120other-level lift, deterministic re-layout and no pan accumulation; the seven-level per-item visibility/input regression catches clipping at both HUD boundaries.


### Final adaptive-layout verification

- Full PlayMode87/87 passed(232.25s), full EditMode96/96 passed(3.02s); final focused8/8 passed, including seven-level item visibility and accepted pointer band, bottom geometry/pixels, inset reflow, settings rail and optional room-lift/pan behavior. Final regression includes category/toast/stash landing tests.
- Four actual Device Simulator profiles passed in one live Level03 scene: iPhone12Pro1170x2532, iPhone8 750x1334, Pixel5 1080x2340 and iPadAir4 1640x2360. Actual rendered bottom pixels are blue at10/50/90percent width; toolbar gap is within float rounding of0. Controls stay above the gesture region and tray clearance stays positive. Real stash pointer picks and board/background UV agreement pass after each device change.
- Final native state check: Level03 running in the original iPhone12Pro Simulator, production FileSaveStore restored, no MemorySaveStore override, opaque underlay rejects raycasts. Unity console0errors; convention validation0warnings. Independent final read-only review reports no remaining findings.
- Changed sources: FirstLevelView.StorageHud.cs, FirstLevelView.cs, PortraitScale.cs and focused PortraitScale.BottomHud.cs. Existing HUD Canvas/hierarchy retained, with one noninteractive blue fill sibling under the original toolbar. No source art/import, scene/prefab serialization, encrypted item placements, Foundation package or save/model changes. UI lookup is setup-only except cached-transform numeric calculations during layout changes/input; no new startup loads or event subscriptions.
- [Actual screenshots, bounds, source hashes, red/green tests and review](Evidence/level-storage-toolbar/bottom-safe-area/README.md). Backups are in /private/tmp/bottom-safe-layout/backup. No Inspector tasks remain. Device Simulator verification does not claim physical-device testing.

## Lower blue toolbar with larger controls — 2026-11-22

User requests a lower blue bar and slightly larger buttons (supersedes the proposed button reduction). Enlarge the four tool controls112→120 and their icon artwork proportionally; enlarge settings101→108. Lower the decorative blue top edge from row center+24 to row center−8. Keep controls fully above the safe bottom with8units clearance, five equal columns, physical-bottom opaque coverage, existing settings rail and tray clearance16. The result lowers blue top by about28units on the current iPhone13ProMax viewport while controls grow roughly7percent. Existing responsive tray/board calculations follow actual geometry. Scope is Levels01–07 presentation; no menu, save, art, prefab or package changes. Verify existing bottom-HUD and category/pickup tests, seven-scene geometry and native device captures; no new tests for this visual tuning.

Further user steering: lower only the blue upper edge another24units, to row center−32; tool120/settings108 dimensions and positions remain as just reviewed. Final height=safe-bottom inset+36canvas units,52units below the original +24 policy. This supersedes the first −8 tuning above.

Lower blue toolbar verified:8/8 focused PlayMode tests pass, covering all seven levels and settings/pickup. Twelve iPhone12/13/14 Simulator profiles confirm shortened bar and120/108controls, safe touch bounds, tray separation, room UV and bottom paint.0console errors and0convention warnings. [Evidence](Evidence/level-storage-toolbar/compact-blue-larger-buttons/README.md). Restored Level02/iPhone13ProMax in Play with production FileSaveStore. No Inspector setup needed; physical hardware verification remains outside Simulator evidence.

## Lower buttons and tray together — 2026-11-22

User asks the five buttons and tray to move slightly downward together. Move the row6canvas units lower by reducing its safe-bottom clearance8→2; the tray follows the same row, retaining16unit separation. Preserve button120/settings108 sizes, equal columns, and the existing blue surface bounds (top=safeMin+buttonHeight/2−24). The blue rim must not move with this row adjustment. Existing settings rail remains anchored to the row and checked within safe area. Verify existing bottom HUD tests across seven levels and dynamic inset changes, native before/after geometry on iPhone13ProMax, and convention validation. No new assets, serialized prefab/scene changes or runtime dependencies.

Buttons/tray down6 verified:4/4 existing bottom-HUD PlayMode tests pass, covering seven levels and dynamic inset reflow. Native iPhone13ProMax Level02 checks prove both row and tray moved exactly−6 while blue height/position remain unchanged.0compile errors and0convention warnings. [Evidence](Evidence/level-storage-toolbar/lower-buttons-tray/README.md). Restored Level02 Play/Simulator/FileSaveStore; no Inspector changes required.

## Shared white-rim/button center line — 2026-11-22

User provides a reference where the white blue-bar rim crosses the middle of all five buttons. This supersedes prior independent blue-top offsets: drive the blue top and edge from the exact same rowY as all five controls. Keep controls120/settings108, safe-bottom padding2, tray16unit clearance, tool order and existing sprites. Runtime uses one shared responsive row rather than device-specific offsets. Verify seven levels and dynamic insets with existing BottomHudSafeAreaPlayModeTests, then exact white-edge/button centers, safe bounds, tray separation and bottom pixels on all12iPhone12/13/14 Simulator profiles; inspect native screenshot. No art/prefab/scene/package or game-state changes.

Shared white-rim/button center alignment verified:4/4 bottom-HUD PlayMode tests pass across seven levels/dynamic insets; twelve native iPhone12/13/14 profiles confirm all five centers equal edgeY within0.1unit, safe hits, tray separation and bottom paint. Native screenshot reviewed; original white band includes edge image center.0compile errors and0convention warnings. [Evidence](Evidence/level-storage-toolbar/button-center-white-rim/README.md). Restored Level02/iPhone13ProMax/Play/FileSaveStore.

## Shorter bar with shared center line — 2026-11-22

User requires less blue height on iPhone12/13/14 while preserving the white rim through all five button centers. Lower the common rim/button row24canvas units from the previous preset, with tray following and16unit tray gap preserved. Keep120/108button sizes. The prior full-rectangle-inside-safe-area rule would prevent this reduction; circular artwork may now extend into the bottom inset, while button centers and more than half of each clickable rectangle remain in the usable region. Clamp the row to physical bottom+half-height+2 to prevent cropping on devices without an inset. Settings expanded rail keeps its independent safe-area clearance so Close/toggles remain fully usable. Blue surface still reaches physical bottom. This supersedes prior row/white-line positions; no device-name branches. Verify updated existing safe-area expectations, actual button-center clicks/settings rail and native12profile alignment/coverage/captures.

Shorter bar/shared line verified:4/4 existing bottom-HUD tests pass across seven levels and dynamic insets, including actual center clicks on all five controls and full settings rail safety. Twelve iPhone12/13/14 native profiles pass exact shared-center alignment and shortened height=inset+38, physical bounds, usable center/majority hit regions, tray clearance and bottom paint. Native screenshot inspected.0compile errors and0convention warnings. [Evidence](Evidence/level-storage-toolbar/lower-bar-shared-centerline/README.md). Restored Level02/iPhone13ProMax/Play/FileSaveStore; no Inspector work required.


## Glossy mint quota badge (2026-11-26)

User approved the generated mint/teal quota frame matching CategoryToastPanel's rounded glossy bevel. Replace Assets/Sprites/Level01/Counter.png with the approved generated PNG while preserving its GUID, existing Gameplay scene counter binding, 85×34 modern/77×35 fallback badge RectTransforms, text/font/color and all basket/label positioning. Shared Gameplay makes the same frame available in all seven levels, including additional live order slots. Original raster remains recoverable in Git. No scene, prefab, code, gameplay state or loading-key change.

Source: /Users/zhangshuai/.codex/generated_images/01a20db2-d408-79d1-be78-ca79e656a426/exec-33dccbea-5cab-4889-b4d3-5802a4429c9d.png. Keep alpha, single Sprite, bilinear/no mipmaps; native importer max512 and uncompressed color preserve the small glossy rim with bounded runtime texture size. Existing cached counter reference/lifetime unchanged. Verify exact approved bytes and preserved GUID, native shared binding/import dimensions, existing 15-profile/seven-level HUD runtime/layout test and a native image. No new tests for this asset-only replacement; physical devices unverified.


Verified 2026-11-26: approved PNG bytes exactly match the replacement, GUID c33e45ea451ea43919ee04fa5c857386 is preserved, native Sprite texture is 512×228 with alpha. Shared Gameplay counter binding is the only scene reference, so all seven levels reuse the updated frame without code/scene/prefab changes. Existing **15-profile/seven-level HUD** PlayMode test passed **1/1**, job `35bc81668c6645e2be6d17a6352a115a`. Native iPhone 14 Pro Max level03 capture visually confirms mint glossy frames, readable counts and unchanged label/basket layout. Foundation validator/diff checks passed with existing ownership advisory; fast Play settings remain 1/1. No new runtime load or object; only the shared texture changes. Physical-device check remains unverified. [Evidence](../Evidence/glossy-quota-badge/verification.json).


## Locked tools in levels01–07 (2026-11-26)

User requests supplied gold lock image on the first seven levels' four tool buttons. Replace only inner prop Icons with ToolLock.png, preserving circular button art, positions, responsive size and settings gear. Set these buttons non-interactable with no disabled-color tint; existing shared input/sound checks ignore disabled buttons. Leave level8+ original art and button behavior unchanged. No gameplay/economy/save/15second idle-hint changes. Runtime owner remains FirstLevelView.BuildStorageHud; native LevelStorageHud prefab holds direct lock Sprite reference namedToolLock. Import exact user PNG bytes into Assets/Sprites/UI/LevelStorage/ToolLock.png, no Resources lookup per button. Scoped editor authoring updates only asset reference; full HUD builder retains it. Missing lock reference warns and preserves old icon while maintaining disabled behavior. Verify all7levels, replay, harmless clicks, working settings, original asset hash, capture and source/native diff/conventions.

Reference refinement: keep original blue circular base and cream/gold rim at full color, gold lock centered. Set Transition.None BEFORE disabling the button, preventing the disabled tint tween from graying the base. Check actual CanvasRenderer tint, not just Image.color.

Verified2026-11-26: imported PNG SHA256 matches supplied file exactly. Native art-template edit adds only ToolLock Image reference; existing art is untouched. First-level red check failed for interactable tool; final2/2PlayMode cases passed (job `800f34350bdf41ae8481c4e32a418c6d`), covering all7levels, correct lock icons, disabled clicks, real CanvasRenderer full-color tint, settings/replay and six portrait captures. Native Level7 image visually matches the supplemental lock reference. Console0errors and foundation validation pass (existing ownership advisory); no dependency lookup or new per-frame work. UI geometry and original other-level branch remain unchanged. [Evidence](../Evidence/first-seven-locked-tools/verification.json).


## Lock optical centering (2026-11-27)

User requests a small rightward adjustment to the supplied gold lock in the existing blue circular tool base. Shift only the four locked inner Icons by+4design units horizontally; retain vertical position, dimensions, Sprite, button/hit-target geometry and settings. Apply only when level01–07 uses ToolLock; preserve future-level normal prop positions. Native alpha readback confirms the lock artwork is asymmetric (171x207canvas, visible alpha X11..152center81.5vs85.5canvas center). Use a small optical offset to align with the existing blue base. Verify seven-level inert/setting/replay regression and two-size native captures, no layout/prefab/art changes.

Verified2026-11-27: only locked Icon anchored X changes0to4; dimensions, vertical placement, button layout and artwork bytes stay unchanged. Existing seven-level/settings/replay and six portrait-capture checks passed2/2 (job `79770f43ab6b4193b835ffd0399ce819`). Native720Level7 image reviewed for optical centering; Console0errors, diff check and foundation validator pass (existing ownership advisory). No new runtime work, scene/prefab changes or device claim. [Evidence](../Evidence/tool-lock-centering/verification.json).
