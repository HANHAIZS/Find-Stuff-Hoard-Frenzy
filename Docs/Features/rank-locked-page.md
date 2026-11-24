---
id: rank-locked-page
title: Rank locked-page presentation
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-24
---

# Rank locked-page presentation


Current header revision (2026-11-24): blue height160, title y=-165, body/grid shifted100units upward. This supersedes the original header/grid offsets recorded below; see [compact-menu-headers.md](compact-menu-headers.md) for current geometry and verification.

## Goal

Fill the existing Rank page with the user-provided header, Leaderboard plate, framed artwork and Unlocks at level 30 caption, matching the supplied layout while retaining shared wallet/settings/navigation.

## User-visible behavior

- Rank uses the common blue background, with a full-width blue top bar and a light bottom rim.
- The supplied rounded plate straddles the top-bar bottom edge. Its centered white outlined caption is exactly Leaderboard.
- The supplied illustration is centered in the main page, clipped to rounded corners inside its supplied dark-blue frame. Fill and center-crop the illustration to the nearly square frame, as in the reference.
- The centered caption below is exactly Unlocks at level 30. Both captions use MikadoBlack.
- Rank is a static locked preview, with no leaderboard entries or new interactions. Switching tabs hides all Rank art and preserves the existing smooth selection.
- Wallet and settings remain visible and interactive above the top-bar decoration; bottom navigation remains accessible. Test 720x1560 and 1080x1920 portrait layouts.

## Out of scope

Leaderboard networking, real entries, player ranking, actual level-30 unlocking, teams page, gameplay/save/wallet rules, billing, Foundation packages and Blender.

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| State mutation | Existing Command | SelectMenuTabCommand | No new state writes |
| Observable state | Existing Model | MenuModel.Selected | Existing page replacement |
| Shared rules | Existing System | Existing navigation/wallet | No changes |
| Notifications | None | None | Static page |
| Unity presentation | ViewController | ViewControllers/Menu/MainMenuView.Rank.cs | Authored refs; visibility/layout only |
| Asset authoring | Editor | Editor/Menu/MainMenuRankBuilder.cs | Scoped Unity prefab APIs |
| Foundation | Existing UI contract | No edits | Single ClutterHuntApp architecture preserved |

## State and persistence

No new model, state mutation, save schema, version or migration. Level 30 is display copy only in the present seven-level catalog. Existing Commands continue owning navigation/wallet/settings behavior.

## UI, prefab, scene, and Inspector impact

- Existing direct prefab Assets/Prefabs/UI/MainMenuPage.prefab, scene Assets/Scenes/MainMenu.unity. No scene edits.
- Actual host: Content/Layers/Pages/SafeArea/PageContent/RankContent. Replace the Rank Heading with the supplied title plate; add LockedContent containing mask/art/frame and the unlock caption.
- Header decoration mounts under Content/Layers/Pages/Background/RankTopBar, behind the shared wallet and settings; MainMenuView toggles it with Rank selection. It extends to screen top above the safe area; controls remain inside SafeArea.
- Source Sprite assets: Assets/Sprites/UI/MainMenu/Rank/{HeaderEdge,TitlePlate,LockedArtwork,ArtworkFrame}.png, direct prefab dependencies. Generated RoundedMask.png is a small sliced alpha mask in the same folder. Reuse existing Assets/Sprites/UI/MainMenu/NavigationBase.png byte-identical to the newly supplied top-bar PNG; do not duplicate it or modify its importer.
- MainMenuView owns one Canvas, seven existing layers, ordering, cached Rank refs, viewport/safe-area changes and menu lifetime. No extra Canvas or Resources keys/loaders/popups. Existing Pages gates still compose settings/loading; decorative graphics never raycast.
- No Stack/Replace popup changes. Preserve existing popup lifecycle and gates. Rank assets die with the menu instance, and repeat visits reuse the same children.
- Only Rank Heading, new Rank children, new MainMenuView refs and focused page/layout hooks may change. Other authored transforms/Image fitting/text/Sprite refs and Inspector overrides are protected. Editor build checks required art before saving. No runtime asset loading/failure path introduced.

## Integrations and failure behavior

Entire page is offline. No SDK/consent/hot update or network. Tab changes remain command-gated. Switching away hides the standalone backdrop as well as RankContent. Scene teardown leaves no external Rank instance or listener. No new per-frame work beyond existing viewport change detection.

## Performance considerations

Five added direct Sprite assets, one existing Sprite reused. Rounded mask uses the existing uGUI stencil pipeline, no custom material or per-frame texture processing. Cached refs; layout runs only when viewport/safe-area geometry changes. No new subscriptions, searches or dependency lookups.

## Acceptance criteria

- [x] Header/edge/Leaderboard plate match the reference and do not hide wallet/settings.
- [x] Supplied image is centered, cropped and rounded inside its frame; no image bleeds beyond corners.
- [x] Correct MikadoBlack captions remain visible at both portrait ratios.
- [x] Rank tab is selected; switching/reopening preserves one instance and hides Rank-only backdrop on other pages.
- [x] Actual pointer input still reaches wallet, settings and tabs; existing gates work.
- [x] Compilation, conventions, scoped prefab readback and relevant regressions pass.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Conventions | validate_game_foundation_project.py | Passed with 0 warnings in staged project |
| Compilation/prefab | Scoped builder, validator and exact readback | rank-build-final.log: RANK_PAGE_BUILD_OK, Valid=True, Issues=0 |
| Runtime | Rank navigation, wallet/settings reachability and reopen checks | 26/26 PlayMode final, 53/53 EditMode passed |
| Layout | Rendered screenshots at both portrait ratios | Rank-720x1560.png and Rank-1080x1920.png rendered and inspected |
| Scope | Existing prefab document comparison and guarded manifest | Three existing documents changed: Background/RankContent children and MainMenuView refs. Seven removed documents belong only to the obsolete Rank Heading. All other original documents byte-identical |
| Performance | Ref/layout/allocation review | Cached refs, no new listeners/subscriptions or per-frame scans; standard stencil mask only |

## Definition of Done

- [x] Ownership matches implemented files.
- [x] All acceptance criteria verified.
- [x] Existing authored UI remains protected.
- [x] Compile, tests and conventions pass.
- [x] Guarded backup/install and live validation complete.
- [x] Physical-device checks recorded as unverified.

## Decision log

2026-11-19: User supplied an exact Rank layout and requested production. Bounded presentation change in the existing Rank page. Keep shared wallet/settings from earlier menu work; new top-bar decoration sits behind them. Real level-30 unlock/rank service is outside this UI request. Project has no Git repository: use a fresh APFS copy, baseline hashes and guarded installation.

## Verification evidence

Evidence directory: /Users/zhangshuai/Documents/ChatGPT/Hunt/RankUI/evidence. Screenshot directory: its parent RankUI. Staged project: /private/tmp/hunt-rank.6i_yoyaw/project.

- First red test failed because Rank had no locked preview. Final runtime test uses actual EventSystem raycasts to select Rank, reach wallet/settings, respect modal input gating and return across all other tabs without duplicating content.
- Visual QA found the original 200-unit top bar placed the plate too close to the shared wallet. A spacing regression failed (plate top 1420.38, required at most 1364 at the first viewport). Rank-only header height is now 260 and title center is 265 units below the safe top. The final full PlayMode run passed 26/26, including spacing at both viewports.
- EditMode full regression passed 53/53. Final batch authoring completed without compiler errors, prefab Valid=True/Issues=0, staged project convention validation passed with 0 warnings.
- Independent read-only code/spec review found no material runtime, lifecycle or architecture issue. Scoped prefab audit and source hashes prove preservation outside Rank; all four supplied PNGs are byte-identical, and the top-bar PNG reuses the identical existing NavigationBase Sprite/importer. Only the rounded alpha clip mask is newly drawn.
- Physical-device notch/touch rendering remains unverified. Live installation/verification completed below.

## Installation and live verification

Installed 2026-11-19 into /Users/zhangshuai/Clutter Hunt: 22 changed/new files, baseline-hash guards and exact post-copy verification passed. Backup: /Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-Rank界面接入前备份.zip. No scene, save schema, gameplay data or Foundation package edits.

Live Unity refreshed/compiled and returned idle with 0 error console entries. Live prefab readback confirmed Leaderboard, Unlocks at level 30, NavigationBase header height 260, title center (0,-265), correct supplied illustration/frame, hidden rounded-mask graphic and no raycast-enabled Rank decoration. Prefab validator returned Valid=True/Issues=0. Live project convention validator passed with 0 warnings. Final isolated tests passed 26 PlayMode and 53 EditMode; exact installed files match tested source/assets.

## Live preview limitation

After the verified install/readback, entering live Play Mode repeatedly made MCP execute/read-console requests time out (ping not answered), including after the user reconnected MCP. Edit-mode compile, console and exact prefab validation above succeeded before this transition. Automatic selection of Rank in the live editor could not be confirmed; final screenshots/runtime behavior evidence comes from the isolated PlayMode run using the exact installed assets/scripts. This communication limitation does not change the completed UI or add a verified device/runtime claim.
