---
id: levels-header-home-settings
title: Levels header and HOME-only settings
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-24
---

# Levels header and HOME-only settings


Current header revision (2026-11-24): blue height160, title y=-165, body/grid shifted100units upward. This supersedes the original header/grid offsets recorded below; see [compact-menu-headers.md](compact-menu-headers.md) for current geometry and verification.

## Goal

Add the supplied blue header, light lower rim and rounded Levels title plate to the existing Levels page. Show the main-menu settings button only on HOME.

## User-visible behavior

Levels matches Rank/Team header geometry and MikadoBlack title. Keep the existing authored level-button grid (first row y=-430) clear of the new plate; preserve button styles, font size/color, eligibility and callbacks. Settings is visible only on HOME, returns when revisiting HOME and still opens/reuses its existing popup. Hidden stale settings callbacks cannot open a popup on other pages.

## Out of scope

Level unlock rules, gameplay, settings preferences, popup redesign, new art or saves.

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| Mutation/state/rules | Existing project Commands/Models/Systems | Existing menu and settings roles | No new business state |
| Unity presentation | ViewController | MainMenuView.Levels.cs and existing RenderPage/ShowSettings | Cached header ref; HOME-only visibility and stale callback guard |
| Authoring | Editor | MainMenuLevelsBuilder.cs | Scoped prefab mutation and rebuild hook |
| Events/adapters/Foundation | None | None | Unchanged |

## State and persistence

Existing tab commands and settings open/close path retained. No new state, save schema/version or migration.

## UI, prefab, scene, and Inspector impact

MainMenu.unity instantiates Assets/Prefabs/UI/MainMenuPage.prefab directly. Existing single Canvas/seven layer hosts unchanged. LevelsTopBar under Pages/Background sits behind shared HUD; safe-area title stays under Pages/SafeArea/PageContent/LevelsContent. Levels heading is replaced with TitlePlate, grid retains its current authored y positions (first row -430, 180 spacing); the focused builder preserves this geometry on rebuild. All other button/Image/text/Inspector fields preserved, including current font64/off-white.

Reuse existing direct Sprite references Assets/Sprites/UI/MainMenu/NavigationBase.png, Rank/HeaderEdge.png and Rank/TitlePlate.png; supplied files hash-match these existing assets. No new PNG/importer/material/Resources key or loader. MainMenuView owns menu lifetime, visibility and cached layout refs; header extends for safe top inset via existing viewport-change detection. No new Canvas, gate or popup. Existing settings popup remains first-use Resources loading, Replace, same-instance reuse and owner cleanup. Settings/loading gates compose as before. Decorative header graphics never raycast.

## Integrations and failure behavior

Offline page, no SDK/consent/hot update. Missing header reference fails initialization; builder checks all Sprite hosts before saving. Selecting another page hides settings and Levels-only backdrop. Stale settings callback checks current selected page before loading/changing state. Existing popup missing-resource retry/cleanup remains unchanged.

## Performance considerations

One cached RectTransform, layout on existing geometry-change detection, one tab visibility toggle. No scans, allocations or dependency lookups per frame; all art reused.

## Acceptance criteria

- [x] Levels displays supplied top bar/rim/rounded Levels title in MikadoBlack.
- [x] Header clears wallet; title clears button grid; grid clears navigation at both portrait test ratios.
- [x] Levels button fonts/colors/eligibility/callbacks retained.
- [x] Settings visible only on HOME across all tabs and revisits; stale hidden callback cannot open it.
- [x] HOME settings opens/reuses normally and modal gate continues blocking navigation.
- [x] Exact prefab scope audit, compile, tests, conventions and live readback pass.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Project conventions | validate_game_foundation_project.py | Passed; evidence below |
| Compilation/assets | Scoped authoring and UiPrefabValidator | Passed; evidence below |
| Runtime | Pointer navigation, gear visibility, stale callbacks, HOME modal and reuse | Passed; evidence below |
| Layout | 720x1560 and 1080x1920 screenshot/bounds | Passed; evidence below |
| Regression | Full project EditMode/PlayMode | Passed; evidence below |
| Scope/performance | Prefab document diff, guarded backup/install, cached-reference review | Passed; evidence below |

## Definition of Done

- [x] Implemented roles match scope.
- [x] Acceptance criteria have evidence.
- [x] Compile, tests, conventions pass.
- [x] Guarded backup/install and live checks pass.
- [x] Physical-device notch/touch rendering explicitly unverified.

## Decision log

2026-11-19: User specifies exact header assets/title and HOME-only settings. Reuse established Rank/Team geometry (bar260/title-265) and retain the already-authored -430 first-row grid position, which clears the new plate. No actual level-entry policy changes. Existing Rank/Team/Shop tests that assumed a settings gear on those pages must follow the new requirement; retain modal coverage through HOME and stale-offer callbacks.

## Verification evidence

Initial focused test failed because SHOP still displayed settings, demonstrating the changed requirement. Full staged PlayMode regression passed 30/30, including two portrait viewport checks, actual pointer tab navigation, hidden stale gear callbacks, HOME popup reuse and modal navigation blocking. Levels-720x1560.png and Levels-1080x1920.png were visually inspected: header/title clear wallet and button grid; grid clears navigation, text retained at 64/off-white. Scoped prefab audit changes exactly Background children, LevelsContent children and MainMenuView header ref; seven removed docs are the obsolete Levels Heading. All level buttons and unrelated prefab docs remain byte-identical. Reuses supplied hash-identical shared sprites without PNG/importer edits.

Evidence directory: /Users/zhangshuai/Documents/ChatGPT/Hunt/LevelsHeaderUI/evidence. Physical-device notch/touch rendering remains unverified. EditMode and live installation checks passed below.

## Installation and final checks

Installed 15 files with baseline-hash conflict protection and exact copy verification. Backup: /Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-Levels顶部栏和设置显示修改前备份.zip. Final full regression: 53/53 EditMode and 30/30 PlayMode passed. Independent read-only review found no material findings. Live Unity refreshed/compiled; readback confirmed 260-unit LevelsTopBar, NavigationBase/HeaderEdge sprites, Levels title in MikadoBlack at (0,-265), all seven entry captions matching HOME size/color. Live UiPrefabValidator Valid=True/Issues=0, console 0 errors, project conventions 0 warnings. Scope audit confirms all entry-button documents and other-page authored values are byte-identical. Installed scripts/assets hash-match the tested stage. No new art/importer/runtime dependency lookups or subscriptions. Physical-device notch/touch rendering remains unverified.
