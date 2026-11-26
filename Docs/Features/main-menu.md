---
id: main-menu
title: Five-tab main menu and player progress
status: Verified
owner: Project
created: 2026-11-18
updated: 2026-11-26
---

# Five-tab main menu and player progress

## Goal

Use the supplied menu PNGs and approved layout to provide a portrait HOME, five-tab navigation and a progress-backed start button in the existing architecture.

## User-visible behavior

- Startup opens MainMenu, initially HOME. Navigation order is Shop, Rank, Home, Team, Levels.
- HOME uses the garden background; other pages use the shared blue background. Supplied art and top edge are preserved.
- One raised selection surface glides laterally. The destination tab widens, its icon lifts/enlarges and its caption appears. Retargeting preserves momentum and settles on the last click in approximately 0.22 seconds.
- Shop/Rank/Team have titled empty shells; Levels lists the installed seven levels with unavailable entries disabled. No fabricated product or leaderboard data.
- The start button shows Level N and opens that same recommended level. New save starts at 1; victory advances progress; failure/replay cannot lower it. Level 7 is the final available level.
- Existing level headers gain a HOME icon at an unused position; existing restart and next-level controls retain their behavior.

## Out of scope

Avatar, shop purchases, online ranks, teams backend, Level08 content, Blender, and any Foundation package changes.

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| State mutation | Command | Commands/Menu; Commands/Levels/StartLevelCommand | All clicks forward commands |
| Persistent state | Model | Models/Progress/ProgressModel, ProgressSaveData | Completed-through index only |
| Navigation state | Model | Models/Menu/MenuModel | Selection/loading/notice, no disk navigation state |
| Rules | System | Systems/Progress/ProgressSystem; Systems/Menu/MenuNavigationSystem | Progress and checked scene loading |
| Victory integration | System | Systems/Levels/LevelSystem | Command-owned victory records the supplied catalog number |
| Presentation | ViewController | ViewControllers/Menu/MainMenuView partial files; FirstLevelView.Navigation | Cached dependencies and explicit cleanup |
| Repository/catalog | Utility | Utilities/Progress/ProgressRepository, LevelCatalog | Existing Foundation Save contract, explicit seven-entry catalog |
| Editor assets | Editor | Editor/Menu/MainMenuBuilder | Unity APIs only |
| Reusable infrastructure | Foundation | Existing Save and Core packages | No edits |

## State and persistence

Slot clutter-hunt-progress; envelope version 1; schema completedThrough. Existing Foundation FileSaveStore owns primary/backup. No preexisting player-progress schema needs migration. Missing save starts at zero completed; corrupt primary recovers backup; corrupt or newer unrecoverable data is kept and this session continues without overwriting it. Failed writes retain in-memory progress and retry on pause/menu entry. Replayed completed levels do not write again. Save notices render in nonblocking Toasts.

## UI, prefab, scene, and Inspector impact

- MainMenu scene added first to build settings; existing seven level entries retained.
- Direct-reference prefab Assets/Prefabs/UI/MainMenuPage.prefab; sprites Assets/Sprites/UI/MainMenu, no Resources keys or eager popup loading.
- MainMenuView owns scene-local Canvas, seven semantic sibling hosts under Content/Layers; Pages contains backgrounds/SafeArea/navigation; no child sorting overrides.
- MainMenuView owns Safe Area layout and cached subscriptions. Effects/Toasts never receive input. Navigation is page replacement, no modal stack introduced.
- Blockers owns loading raycast shield and disables Pages until scene load succeeds or fails. No gameplay pause policy changes.
- Existing FirstLevelView component GUID/type preserved. Only new homeNavigationIcon references are added to seven scenes. Existing caption/Image fitting/Sprite/data references are protected.
- Scene exit destroys menu/prefab instances, listeners and subscriptions. No persistent MonoBehaviour singleton.
- UI layer adoption recorded in Docs/Foundation/UiLayers.Project.md.

## Integrations and failure behavior

Offline menu requires no network/SDK/hot update. Validate catalog range, unlocked state, build scene existence before loading. Invalid loads preserve page, clear loading gate and show notice. Repeated start requests while loading are ignored. Future/corrupt saves are preserved. No model deletion or external integrations.

## Performance considerations

16 Sprite images load through direct references once per menu scene. No duplicated popup residency. Five cached animation records; no per-frame LINQ, scene scans, dependency resolution or subscriptions. Layout only reacts to viewport/safe-area changes or an active transition. Save writes occur on new completion and retry boundaries.

## Acceptance criteria

- [x] Five correct tabs, backgrounds, top line and progress button match the approved layout.
- [x] Rapid switching leaves exactly one selected item and one visible page.
- [x] Actual pointer raycasts reach all tabs, unlocked levels and start/return controls.
- [x] Progress round-trip, corrupt backup, future protection and completion/replay behavior pass tests.
- [x] 9:16 and 9:19.5 layouts render with accessible controls.
- [x] Original tests, compilation, prefab and convention validation pass.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Red phase | New tests fail because feature absent; previous tests pass | 5 expected failures, 23 passes, red.xml |
| Repository/commands | Progression/EditMode tests, including full serialized scene paths | 34/34 passed, edit-verified.xml |
| Unity compilation | Successful batch build without compiler errors | Passed, build-final.log and PlayMode compilation |
| Asset structure | Prefab validator and exact Sprite bindings | Valid=True, no issues; 11 original PNGs copied without edits |
| Runtime | PlayMode raycasts, rapid switching, scene transitions, restart and existing next-level button | 7/7 passed, play-verified.xml |
| Layout | Unity screenshots at 720×1560 and 1080×1920 | Both rendered and inspected; button bounds asserted |
| Conventions | validate_game_foundation_project.py | Passed with 0 warnings in staged project |
| Performance | Cached dependency/subscription/allocation review | Dependency lookups limited to initialization/command setup; subscriptions released |

## Definition of Done

- [x] Documented ownership matches final implementation.
- [x] Acceptance criteria implemented and verified with fresh evidence.
- [x] Assets generated using Editor APIs; existing references preserved.
- [x] Compilation, focused runtime tests, original tests and project conventions pass.
- [x] Guarded installation and recoverable backup complete.
- [x] Remaining physical-device checks reported; status updated only after evidence.

## Decision log

2026-11-18: User corrected the team/levels icon mapping and excluded energy/currency/settings, then approved the concrete layout and requested implementation. User-provided design approval is the implementation authorization. Source project has no git repository; use an APFS-cloned temporary project and guarded file installation.

## Review and installation evidence

Independent code review completed without significant actionable findings. Serialized scene audit identified full-path nextScene values; a regression test first failed (expected 2, received 0), then passed after path normalization. All seven existing scenes differ only by the new HOME Sprite reference and serialization of the unchanged false horizontalRoom default where previously omitted. Source item PNGs and encrypted level data are unchanged.

Physical iOS/Android notch rendering and application suspension remain device checks; editor tests cover two viewport ratios and persistence through the real save abstraction.

Installed 2026-11-18 into /Users/zhangshuai/Clutter Hunt: 88 files (15 existing files replaced, 73 created). Previous file contents and the installation manifest are preserved in /Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-主界面接入前备份.zip. Live Unity refresh/compilation completed, console returned zero error entries, active scene is MainMenu, live convention validator passed with zero warnings. Runtime evidence is from the isolated project using the exact installed scripts and assets; live serialized readback also verified the prefab and startup scene.

## Navigation polish — 2026-11-18

User requests the smooth lateral selected-tab motion in the video, overall layout closer to the reference and a continuous white outer rim. This bounded refinement keeps the existing page/navigation/progress architecture, seven playable levels and all previously excluded economy/settings features. Replace the five separately fading selected backgrounds with one shared, opaque moving selection surface. Its left/right top-edge strips meet the selected cap at its actual white shoulder baseline, leaving no straight line through the raised area. Reuse existing supplied sprites and keep all decorative surfaces noninteractive. The user supplied 矩形 14@2x.png, imported without pixel edits as Assets/Sprites/UI/MainMenu/NavigationBase.png and used as a unified full-width glossy base. The earlier optional flat-blue asset is not required.

Preserve velocity during retargeting with a critically damped motion update; active icon lift and caption fade track selection independently. No reset to zero velocity on rapid clicks. Author timing and geometry as serialized fields. Reduce play button to 380×184 and position at 205 design units from the safe bottom, matching the reference spacing. Keep all original actions/labels and existing canvas/layer owners.

Acceptance: only one selected surface exists and stays opaque during the entire motion; no detached double bump, white seam or line through the selected cap; new click does not teleport the moving surface; endpoints match target tab, tabs remain raycastable throughout motion; original transition/start/return/next-level/persistence tests remain green; inspect rendered midframes and both portrait aspect ratios. The polish is not verified until those checks and project conventions pass.

### Polish verification evidence

- Source-video transition inspected at 30 fps: one raised selection surface moves laterally, while icons lift/settle and captions fade. Replaced the old multiple-bulge crossfade accordingly.
- Motion regression first failed because SelectionFrame did not exist; the final runtime checks confirm one opaque shared surface, no teleport/velocity reset on retarget, closed left/right white-edge joints and exact final selection.
- Review found a resize issue; the new test failed before caching the previous laid-out safe width, then passed after fixing it.
- Final PlayMode suite: 10/10 passed, polish-play-final.xml. Includes original start/return/next-level/storage tests, continuous-motion/resize regressions, two portrait layouts and rendered animation recording.
- Inspected Unity screenshots at 720×1560 and 1080×1920, plus 48 actual rendered animation frames. Preview GIF is /Users/zhangshuai/Documents/ChatGPT/Hunt/MainMenuPolish/Navigation-Preview.gif.
- Project convention validation passes with 0 warnings in the isolated project.
- No scene, level data, player save schema, QFramework architecture or Foundation package changes in this polish. Only the main-menu prefab, menu presentation/Editor build tooling, tests and this spec change; 12 direct-reference sprite images including the new unified navigation base.

- Final EditMode suite: 34/34 passed, polish-edit-final.xml.
- Installed 13 changed/new files with exact-content verification and preserved prior contents in ClutterHunt-导航动画优化前备份.zip. No existing scene or level files replaced. Live editor compilation completed with zero error console entries; live convention check passed with zero warnings; prefab readback verified a single SelectedTab image, two white top-edge strips, NavigationBase sprite and the new timing/button geometry.
- Physical device notch/suspension checks remain unverified, as before; this polish verifies editor runtime at the stated portrait viewports.

## Divider alignment and MikadoBlack — 2026-11-18

User reports divider lines outside the visible selected-tab background, then requests all UI fonts use MikadoBlack. SelectedTab.png has transparent side wings; logical tab bounds do not equal visible blue body edges. Keep logical hitboxes and smooth motion, but suppress every decorative divider within the moving selected surface (including adjacent boundaries); the source image's visible sides form the selected boundary. Cache optional divider Image bindings, never Find transforms per animation frame. Nonselected gaps retain their separators.

Import the existing local mikado-black.otf into Assets/Art/Fonts/MikadoBlack.otf without modifying its font data. MainMenuPage's Text components and runtime-created level Text use this same direct-reference font with FontStyle.Normal (the source face is already Black). Each FirstLevelView gets an explicit shared font binding; do not introduce a repeated Resources lookup. Preserve unrelated scene references and UI captions. Mikado Black lacks CJK glyphs; retain Unity's dynamic per-glyph system fallback for existing Chinese strings. Font data is included in builds. Menu builders use the same font and level label factory uses it for all newly created labels/popups.

Acceptance: selected-adjacent dividers never protrude outside the cap/body or cross the moving surface; no font remains LegacyRuntime on the main-menu prefab or level runtime Text; glyphs Home/Level/digits come from MikadoBlack; existing CJK captions remain legible through fallback. Original navigation/scene/progress tests, both portrait screenshots, convention and compilation checks pass.

### Divider/font verification

- Two regressions first failed for the selected-adjacent separator and LegacyRuntime font respectively, then passed after the cached divider occlusion and shared MikadoBlack bindings.
- A third screenshot-found regression failed with zero generated Home-caption vertices; the 46-unit caption box and overflow handling restore visible glyphs without reducing the requested font weight.
- PlayMode final: 12/12 passed, including switching midframes, all live menu/level Text font references and FontStyle.Normal, nonzero caption glyph geometry, Chinese fallback glyph availability, start/return/next-level/progress/storage and both portrait layouts.
- Independent review found no material issues. The importer retains the source family name Mikado; Chinese uses Unity/OS global dynamic fallback, not an embedded CJK font. Physical device glyph availability remains a device check. Removed an ineffective explicit importer fallback-name assignment.
- Font source is an existing local mikado-black.otf, copied byte-identically into Assets/Art/Fonts/MikadoBlack.otf. No extra font atlas, SDF materials or duplicate font files introduced. Seven level scenes differ only by interfaceFont; all Sprite/data references remain unchanged.

- Final EditMode regression: 34/34 passed. Installed 19 changed/new files with hash guards and backup ClutterHunt-分界线与字体修改前备份.zip. Live Unity compilation completed without error entries and convention validation passed with 0 warnings. Main-menu Text references, seven level scene font dependencies, adjacent-divider disabled state and 46-unit caption box verified through live Unity APIs.

## Coins and energy adoption

Coins/energy are now owned by [main-menu-wallet.md](main-menu-wallet.md). The shared HUD stays under Pages/SafeArea across all tabs, with headings moved below it. MainMenuView caches wallet bindings and subscriptions; all navigation/divider/font policies remain in place. Level entry/replay is now gated and charged by project wallet commands/system; no-energy result UI exposes a Home action.

## Main-menu settings adoption

Settings UI/preferences are owned by main-menu-settings.md. Startup loads only the gear; popup prefab/art are loaded via Resources on first open. Wallet overlap offsets are revised by this feature without changing balances or recovery rules.

## HOME start-label close-up refinement — 2026-11-19

User rejects the previous start-label rendering and supplies a close-up Level199 reference. Refine only HOME PlayButton/ProgressLabel typography: retain MikadoBlack and dynamic Level N; same 64 height, horizontally condense to 0.94, lift 6 units, use sampled off-white RGB(252,254,251), brighter green outline 2.5 units and a 3-unit downward green shadow. Target is the reference's tighter word width, higher optical alignment and deeper lower green edge. No button PNG/geometry/position or energy typography/rules changed.

Ownership: Editor-only authoring in MainMenuTypographyBuilder.StylePlayLabel reused by MainMenuBuilder. Existing MainMenuView progression binding still owns Level N at runtime. MainMenuPage direct prefab contains the Text/Outline/Shadow. No new runtime component class, state/commands/model/system, Canvas/material/image/Resources key or save change. Existing page gates/callbacks remain. The extra standard text shadow duplicates glyph vertices once; no new per-frame callbacks or lookups.

Scope is the label RectTransform, Text, Outline and one Shadow component only. Preserve all other serialized documents, including timer. Validate compile/prefab/conventions and render both portrait ratios. For visual evidence, use the same Level199 text temporarily inside capture tests only, also retain actual Level1 screenshots; never change progress/save values or authored gameplay caption to 199. No new automated tests for this reversible visual adjustment; existing capture is reused. Physical-device checks remain unverified. Verification: existing capture passed 1/1, both portrait ratios rendered and inspected with actual Level1 and temporary Level199 text. Capture-only source restored before installation. Prefab Valid=True/Issues=0, compile succeeded, convention validation passed with 0 warnings. Exact prefab audit confirms only ProgressLabel GameObject/RectTransform/Text/Outline and one new Shadow differ; all other documents unchanged. Live guarded installation completed: 4 files installed after baseline checks and exact verification, backup ClutterHunt-开始按钮字形接入前备份.zip. Live compile/console and exact prefab readback checked. Live convention validator passed with 0 warnings. Evidence and screenshots: /Users/zhangshuai/Documents/ChatGPT/Hunt/PlayLabelRefineUI. No level progression, wallet, scene or image changes.

## Levels entry-button typography alignment — 2026-11-19

User requests the Levels entry-button text size/color match the current HOME entry button. Read source values from serialized HOME playLabel: MikadoBlack, fontSize 64, RGBA(252,254,251,255). Only Text.fontSize and Text.color of the seven levelButtons captions may change. Keep existing button geometry, caption transforms, outline, text content, progression eligibility and callbacks. Rebuild authoring copies fontSize/color from playText rather than the old 38/white values.

Ownership remains project Editor authoring in MainMenuBuilder; MainMenuView and existing command/system paths remain unchanged. MainMenuPage is a direct-reference prefab mounted in existing Pages, with no new resources, components, state, persistence, networking or per-frame work. Backup under /Users/zhangshuai/Documents/ChatGPT/Hunt/LevelsButtonTypography/backup.

Verification: exact serialized/live readback of all seven captions against HOME; scoped prefab-document diff proving only font size/color changed; runtime rendered Levels preview, caption fit, unchanged button interactability; existing prefab/convention validators and error console. This reversible visual-only change adds no tests. Physical-device rendering remains unverified. Status: implementing.

Levels typography alignment verified: all 7 saved captions exactly match HOME fontSize 64 and RGBA(252,254,251,255). Unity automatically maintains disabled Best Fit maximum at 64 when authoring size 64; this metadata is the only additional Text change. Scoped diff proves all other prefab documents unchanged. Runtime live readback measured each caption at 191–201 units preferred width within 280-unit rectangles with generated glyphs; captured and inspected Levels-preview.png. Existing progression eligibility retained (live session levels 1/2 enabled, 3–7 disabled). Rebuild authoring copies HOME size/color. Live refresh/compilation completed, UiPrefabValidator Valid=True/Issues=0, error console 0 entries; project convention validator passed with 0 warnings. No new tests for this reversible typography edit. Evidence/backup: /Users/zhangshuai/Documents/ChatGPT/Hunt/LevelsButtonTypography. Physical-device rendering remains unverified.

## Adaptive bottom navigation —2026-11-22

User requests the same bottom safe-area adaptation for MainMenu. Native iPhone12Pro inspection: backgroundBar covers physical bottom, but GlossBackground and SelectedTab end at safe-area bottom, producing a dark horizontal join and a detached blue strip below. The interactive row is also flush to the safe boundary.

Keep five tabs, captions, original Sprites, widening/lift animation, momentum/rapid retarget behavior, pages, loading/popup gates and save rules. Use one full-bleed BottomBar plus an opaque noninteractive underlay to cover transparent art padding; disable the redundant GlossBackground rather than layering a second gradient ending at the safe boundary. Controls remain inside safe bounds with8design-unit bottom padding. Background/selected surface/dividers extend to physical bottom while the selected crest and top edge stay at their authored heights. Preserve tab control sizes, icon/caption positions and authored Image Preserve Aspect values.

MainMenuView.Layout owns geometry derived from actual RectTransform viewport/safe-area bounds, reacting to viewport/inset changes and current selection animation. One new serialized navigationUnderlay reference binds a scene-local Image in the existing Pages layer. No Canvas or architecture added. To extend the original selected crest without vertical distortion, this requirement explicitly owns converting only the noninteractive SelectionFrame Image from Simple to Sliced, with native selected-Sprite border(32,16,32,282) and PPU multiplier358/184. Source PNG bytes and Sprite identity remain unchanged. All button Image types and fitting stay protected.

Native Editor builder patches only this backdrop/selection configuration in Assets/Prefabs/UI/MainMenuPage.prefab and the SelectedTab importer border; MainMenuPolish invokes the patch to keep future authoring reproducible. Assets remain direct references, with no new Resources key or startup load. Instance dies with menu. Cached bindings and numeric layout only; no new subscriptions or business mutation.

Verification: native RectTransform safe-inset reflow and full-bleed geometry, real five-tab pointer clicks/rapid switching, fixed-height selected crest mesh across changing bottom insets, rendered bottom pixels, current captions and selected page; existing selection/top-edge alignment, menu/loading/popup behavior; actual iPhone12Pro/iPhone8/Pixel5/iPad simulator changes and screenshots; focused/full Unity suites, prefab readback, source PNG hashes and project conventions. Restore original MainMenu/iPhone12Pro Play Mode. Evidence: Docs/Features/Evidence/main-menu/bottom-safe-area. Physical mobile hardware is outside desktop verification.


### Final adaptive navigation verification

- Full PlayMode90/90 passed(236.49s), full EditMode96/96 passed(3.15s), focused3/3 passed. New geometry and crest-mesh checks were observed failing before implementation; bottom-pixel coverage is also retained as regression evidence. Existing actual pointer/rapid switching, selection momentum, edge/divider alignment, viewport changes, popups/wallet/loading and all five page tests pass.
- Four actual Simulator profiles checked in one live menu: iPhone12Pro1170x2532, iPhone8 750x1334, Pixel5 1080x2340, iPadAir4 1640x2360. Selected surface/background reach physical floor within float rounding; hit areas retain positive safe-bottom clearance, Home play control stays above raised selection, five wired tab callbacks/rapid retargets settle, and bottom pixels remain navigation blue. Device callback checks supplement rather than replace runtime EventSystem pointer tests.
- Native Page prefab validator: Valid=True, Issues=0. Repeated native authoring twice preserves underlay behind original gradient, only one selected surface, Sliced border(32,16,32,282) and PPU1.945652. All original MainMenu PNG hashes match; button Image fitting/types/captions/callback bindings remain intact.
- Final native check restores MainMenu in iPhone12Pro Simulator Play Mode with production FileSaveStore, no MemorySaveStore override, correct selected-bottom alignment and original progress display. Unity console0errors; project conventions0warnings. Independent read-only review: no findings.
- Changed sources: MainMenuView.cs, MainMenuView.Layout.cs, Editor/Menu/MainMenuNavigationLayoutBuilder.cs, MainMenuPolish.cs; scoped native MainMenuPage.prefab and SelectedTab.png.meta authoring. Existing Pages host and Canvas retained, no new business/save state or resource loaders. One white-pixel fill Image and sliced UI mesh add minimal geometry; layout uses cached bindings and numeric transforms.
- [Actual device captures, source hashes, red/green tests, authoring and review](Evidence/main-menu/bottom-safe-area/README.md). Backups: /private/tmp/menu-safe-layout/backup. No Inspector work remains; physical-device testing is outside this desktop validation.

## Fixed-height correction for iPhone12/13/14 —2026-11-22

User explicitly rejects increasing navigation height by the home-indicator inset and supplies a fixed-height reference. This section supersedes the prior adaptive-height policy. Normal bar remains144design units, selected crest surface184, anchored at physical bottom; safeArea height is never added to either. Width still follows the viewport/safe horizontal bounds and existing selected widening/momentum.

Adapt touch rectangles within the fixed bar to start above the actual safe bottom, while visual icons/caption fit inside the fixed surfaces using uniform scaling and compact visual padding capped at24design units. Noninteractive text may use the lower visual region; actual button hit rectangles remain inside the safe area. Preserve icon aspect ratios and cached caption scale endpoints. No bar/body stretch, no extra colored safety strip. Keep the authored21unit HOME Play-to-crest gap by repositioning the start button relative to fixed crest rather than safe-bottom offset. Other page/header/business rules remain out of scope.

Scope first: the twelve mini/base/Pro/ProMax/Plus variants across iPhone12,13,14. Unity provides six profiles; add missing UI-only portrait profiles as project Settings/DeviceSimulator data, not package upgrades. Record resolution/safe-inset provenance and distinguish simulator checks from physical devices. Preserve source art/prefab fitting and current layered backdrop/crest bindings. Tests must assert actual bar144/crest184 across inset changes, safe hit rectangles, icon centers, fixed HOME gap, original navigation motion/gating and complete content. Native device matrix records canvas and physical heights, screenshots and selection behavior. Restore MainMenu with iPhone13ProMax for direct review.


### Fixed-height correction final verification

- Full PlayMode90/90 passed(235.16s); full EditMode96/96 passed(3.09s); focused3/3 passed. The fixed-height regression was observed red at214.4units before replacing inset-added height. Actual pointer tests run with one normal Game View to avoid simultaneous Simulator/Game render-target coordinate mismatch.
- Twelve iPhone12/13/14 portrait Simulator profiles checked in the same loaded menu: all report normal144, selected184 and HOME gap21design units. Width adapts, safe hit rectangles have positive clearance, original wired five-tab retargets settle and bottom paint remains navigation-owned. Native target sizes and captures are recorded per profile. These are simulator layout checks, not physical-device certification.
- MainMenu/iPhone13ProMax1284x2778 Play Mode restored with production FileSaveStore and original progress display; no test save override. Final console0errors and project conventions0warnings. Independent read-only fixed-height review: no findings for the requested portrait scope.
- Changed runtime sources: MainMenuView.cs and MainMenuView.Layout.cs. Cache caption baselines once, keep fixed144/184surfaces, fit visual contents proportionally within them and reserve actual gesture inset in touch rectangles, maintain authored21HOMEclearance. The native builder's comment reflects fixed height; existing art/prefab bindings and underlying source PNGs are retained. Six Editor-only UI profile definitions add missing model choices, with provenance/assumptions documented.
- [Fixed-height reference, twelve captures, numeric matrix, red/green and final reports](Evidence/main-menu/fixed-height-iphone12-14/README.md). No Inspector work remains. Extreme insets beyond this phone portrait scope and physical UIKit testing remain outside this task.

## Shorter navigation preset — 2026-11-22

User requests a further small reduction after the fixed-height correction. Set the normal surface to 128 and selected crest to 168 canvas units (both reduced by 16). Preserve the 40-unit raised crest, the 21-unit HOME start-button gap, existing artwork, callbacks and safe-area hit regions. Update the native prefab authoring path and runtime divider height so regeneration preserves this preset. Scope: MainMenuPage only; gameplay toolbar is unchanged. Verification: existing focused menu PlayMode checks, exact native prefab readback, iPhone 12/13/14 Simulator captures and convention validation.

Shorter preset verification: 26/26 focused menu PlayMode tests passed; convention validation passed with zero warnings; zero Unity console errors; native prefab double-apply retained 128/168/121.8 and playY189. All twelve iPhone 12/13/14 Simulator profiles retained fixed heights, safe hit bounds, constant21 HOME gap and bottom paint. [Evidence](Evidence/main-menu/shorter-height-iphone12-14/README.md). Restored MainMenu Play Mode with iPhone 13 Pro Max and FileSaveStore. No additional Inspector configuration is required; physical-device checks remain outside Simulator verification.

## Background-to-navigation seam — 2026-11-22

Native reproduction: Background host offsetMin.y remains144 after the normal bar is shortened to128; its EnvelopeParent child cannot cover the16-unit gap. Lower the background host bottom to normal barHeight minus2 (126), preserving top anchor and existing image fitting. Apply through native prefab authoring and regenerate consistently. This owns only the page background lower bound; footer and controls retain128/168 dimensions. Verify host/image bottom overlaps navigation on all twelve portrait Simulator profiles, capture pixels immediately above the top edge outside the crest, and run existing focused menu checks plus convention validation.

Background seam verified: native prefab lower bound126; 26/26 existing menu PlayMode checks pass with normal GameView focused; twelve Simulator profiles pass both geometry overlap and pixels immediately above the rim. Convention validation passes with zero warnings and Unity console contains zero errors. [Evidence](Evidence/main-menu/background-seam/README.md). Restored production FileSaveStore in MainMenu Play Mode; no further Inspector work required.

## Navigation icon upper-rim clearance —2026-11-25

User requests visible room between the five bottom navigation icons and upper white border. Preserve fixed128/168bar/crest heights, actual edge position, hit rectangles, caption ownership and navigation motion. Increase the layout content top inset from4to12design units; content fitting lowers/scales the icon block slightly instead of changing the surface. Verify native icon upper bounds, selected/unselected states, captions, real tab switching and the expanded iPhone11–14matrix. See [iPhone11UI adaptation](iphone-11-ui-adaptation.md).

Verification: native11/11Pro/11ProMax UI sweep and original12Home/navigation checks passed, with43UI regression and19combined EditMode cases. [Evidence](../Evidence/iphone11-ui/README.md). Fixed128/168heights, white-edge and touch-rect calculation remain unchanged; only icon/caption content fitting top clearance increases8units. Physical devices were not exercised.

## Position-only navigation icon clearance —2026-11-26

Follow the user's reference: restore the original pre-spacing responsive icon and caption sizing (legacy4-unit fit), then translate icons downward rather than resizing them. Inactive icons move16units and the selected icon moves up to18units (10with no bottom inset); preserve icon center within its existing safe hit target if an extreme inset limits movement. Captions move down up to16units to retain visible separation, bounded at the physical bottom. Preserve128/168bar/crest heights, white-edge position and button rectangles. Frozen zero-inset original size snapshots guard against any further shrinking. Verification: original-size snapshot and all-five-tab/safe-inset PlayMode tests passed2/2, job3a83f9fb1d2e421782816ec29420768e. Zero-inset legacy icon heights remain100.3279inactive/121.4458selected; only positions are offset. No bar, white edge, button rectangle or Sprite changes. The earliershrink-to-clearance method is superseded.

Latest user refinement: lower the five icons another4design units on phone safe-area layouts, retaining all original sizes and the low-inset bottom guard. Unchanged size snapshots and tab hit targets passed2/2 after this refinement (job3a83f9fb1d2e421782816ec29420768e); foundation validation passed with the existing MenuNavigationSystem ownership warning.


## Remove bottom navigation outer vertical rims (2026-11-26)

User marked unwanted vertical dark lines at the far left/right of the main menu navigation background. They are baked into the shared NavigationBase Sprite; keep the original PNG and other page headers unchanged. Create a native Sprite rectangle over the original texture excluding 2% on each horizontal side, stored at Assets/Sprites/UI/MainMenu/NavigationBaseEdgeFree.asset, directly referenced only by MainMenuPage BottomBar. No extra texture. Preserve internal tab dividers, white top rim, fixed heights, all icon positions/scales, selection motion and button input/audio.

Native authoring method RemoveOuterRims modifies only the BottomBar Sprite reference; the existing navigation rebuild path also selects the derived Sprite so future builds retain the fix. Verify exact native reference/rect, unchanged other prefab properties and a native simulator capture/layout regression. No gameplay/save/Resources/lifetime changes, runtime work or physical-device claim.


Verified 2026-11-26: native derived Sprite rect is (28,0,1316,374) over the unchanged NavigationBase texture. MainMenuPage prefab diff contains **only one BottomBar Image Sprite reference**; no geometry/icon/divider changes. Existing twelve-profile iPhone 12/13/14 navigation/layout test passed 1/1, job `3190549c3ce448e1a7d3711695a9e39b` (all five tabs selected on every device). Native iPhone 14 Pro Home capture visually confirms removed outer lines and intact internal dividers/top rim. Convention and source/native diff checks pass with the existing ownership advisory. No new runtime work or duplicate texture; no physical-device claim. [Evidence](../Evidence/main-menu-outer-rims/verification.json).


## Elastic navigation icons and captions (2026-11-26)

Reference: supplied 2026-11-26 15-28-11.mov. Native AVFoundation frame inspection around 1.10–1.70s shows selected icon quickly expands and rebounds, with a small caption pop. Preserve the existing critically damped lateral selection surface, five-tab widths, base sizes, icon rim clearance and accepted click sound. Compose a short underdamped visual spring onto icons/caption groups only; never scale hit targets, bar, crest or dividers. Icon overshoot stays modest (about 7%), caption follows with about 12% overshoot and a tiny vertical lift; return exactly to authored scale/position. Allow repeat clicks on the current tab to replay the feedback. Rapid retargeting preserves current spring positions, bounds repeated impulses and settles cleanly. Use unscaled time and cached per-tab state, no coroutine, allocation or dependency lookup per frame. Reset visual offsets on owner disable/pause. Startup renders the normal resting Home state without a bounce.

Implementation belongs in MainMenuView focused NavigationBounce partial, composed by LayoutTabs and existing AdvanceSelection; no prefab/scene/art changes. Verify overshoot/rebound/rest endpoints, same-tab re-click, interruption, timeScale zero, preserved geometry/selection and existing main menu click/audio/layout regressions. No physical device claim.


Verified 2026-11-26: **29/29** focused menu/layout/audio PlayMode cases passed, job `09558f3688c6469d97995ed023fb7b30`. New actual-pointer repeat-click regression first failed for absent icon overshoot (`ca2c148c52044ab7bb2f2cca254eca88`), then verified icon overshoot/negative rebound and caption overshoot on all five tabs, exact authored scale/position restoration, rapid retargeting and timeScale-zero settling. Existing navigation hit targets, varied safe insets, original resting icon size/rim clearance, selection/top-edge/dividers, popup/navigation and click-audio behavior passed. Reference was decoded with AVFoundation and its 1.10–1.70s navigation frames reviewed. No scene, prefab, artwork or serialized layout changed. Native compiler check passed; conventions pass with existing ownership advisory; source diff check and fast Play 1/1 preserved. Physical devices and profiler timings were not measured; complete project suite was not run. [Evidence](../Evidence/navigation-elastic-feedback/verification.json).


## Start button level-caption reference (2026-11-26)

User supplies Lanhu text-layer data (660×1434 reference: Level199,232×58.5,98%opacity, hard shadow X3/Y0, color#046C02) and the desired green-button rendering. Preserve dynamic Level N from ProgressModel and MikadoBlack, current button dimensions/navigation clearance and responsive placement. Treat source absolute222/1120 as reference-artboard coordinates, not fixed screen coordinates: the existing responsive button owns placement and the text remains centered inside it. Map reference ink dimensions to720-design-width:253.09×63.82. Author font76 with per-axis transform calibrated from actual Mikado glyph bounds for the sample Level199; dynamic single-/multi-digit numbers retain the same styling.

Set near-white text alpha98%; use matching dark-green outline and hard offset shadow, shadow3*(720/660)design units to the right and0vertical, with no blur. Compensate effect distances for the text's calibrated scale so the visible offset remains exact. Author only ProgressLabel via native prefab API; existing full typography/rebuild uses the same helper. No runtime progress/format/scene/asset-loader changes. Verify rendered mesh stays within the green button for Level1/7/199, sample dimensions, dynamic progress caption, Mikado and native screenshot; source/native diff and conventions. Physical-device check remains unverified.

Verified 2026-11-26: native ProgressLabel font76, calibrated scale(.8137971,1.012987), alpha.98; matching #046C02 outline and hard right shadow3.272727 design units. Prefab diff is limited to this label and its effects; button geometry, actual Level N formatting and all other controls are unchanged. New rendered-mesh regression first failed for original sample width250.191, then all5focused PlayMode tests passed (job `a70e1aac58e1443cbe345e3936123f55`), including actual progress updates, Mikado and twelve iPhone12/13/14 layout profiles. Native iPhone14Pro Home capture reviewed: centered tall white caption, clear green edge, no clipping. Console0errors, source diff check and foundation validation passed (existing ownership advisory); fast Play1/1 retained. Physical devices were not tested. [Evidence](../Evidence/start-button-caption/verification.json).


### Start-caption edge refinement (2026-11-26)

User requests a small leftward adjustment of the dark-green edge. Reduce the hard shadow offset from3to2reference pixels (720-design-width:3.272727to2.181818), retaining zero vertical offset. Preserve outline, white text transform/size/position, dynamic numbering and button geometry. Apply through the existing scoped native prefab authoring helper and verify the exact serialized delta plus rendered-caption regression.

Verified: native prefab diff changes only Shadow.effectDistance.x from4.021552to2.6810346local units (visible shift left1.090909design units). Existing Level1/7/199 rendered-caption regression passed1/1, job `ef7ceefccc474af0a707751e38bd2aa6`; fresh console0errors and foundation validator passed with existing ownership advisory. Editor was running during the first attempt, so prefab writing was correctly skipped; stopped Play Mode, applied the native change and ran the successful check from the stopped state.


## Navigation bounce only when switching (2026-11-26)

User supersedes repeat-click feedback: switch between different tabs retains existing icon/caption spring; clicking the selected tab does not start or restart a bounce. Preserve click sound, selection surface, hit targets, geometry and interruption/timeScale-zero behavior. Current in-flight spring may finish normally without a new impulse. Scope: remove repeat-click kick in MainMenuView.OnNavigationClicked; keep OnSelected changed-tab animation. Verify all5tabs switch/rebound/settle and repeat-click rest, existing navigation/audio regression; no native assets or layout changes.

Verified2026-11-26: updated5tab regression first reproduced repeat-Shop enlargement1.02 (job `c6e67ce6f39b48f494ca2550eb08bbdc`), then7/7PlayMode checks passed (job `d495e2b0c834429b9ec7ad272492f79f`), including real page-switch overshoot/rebound, same-tab static icon/caption, rapid retargeting/timeScale-zero settling, footer geometry/hit targets and shared click-audio behavior. Console0errors, source diff check and foundation conventions pass with existing ownership advisory. Runtime edit only skips navigation commands for already-selected tab; current animations can finish naturally, click sound remains separate. No scene/prefab/asset changes or new runtime cost. [Evidence](../Evidence/navigation-switch-only-bounce/verification.json).
