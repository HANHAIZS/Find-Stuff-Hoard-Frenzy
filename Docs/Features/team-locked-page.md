---
id: team-locked-page
title: Team locked preview
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-24
---

# Team locked preview


Current header revision (2026-11-24): blue height160, title y=-165, body/grid shifted100units upward. This supersedes the original header/grid offsets recorded below; see [compact-menu-headers.md](compact-menu-headers.md) for current geometry and verification.

## Goal

Fill the existing Team tab with the supplied header, cleaning illustration and frame. Match the completed Rank layout, using Team and Unlocks at level 50 in MikadoBlack.

## User-visible behavior

- Team tab shows blue header, light lower rim, rounded title plate, centered framed cleaning illustration and level-50 caption.
- Shared wallet/settings stay reachable above the title. Navigation keeps its existing smooth animation.
- Portrait safe-area and two tested aspect ratios retain visible art/captions. Switching away hides Team-only chrome; reopening reuses the content.

## Out of scope

Real team services, membership, chat, actual level-50 gating, save changes and artwork generation.

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| State mutation | Existing Command | SelectMenuTabCommand | No new mutation |
| Observable state | Existing Model | MenuModel | No new state |
| Shared project rules | Existing System | MenuNavigationSystem | No new rule |
| One-shot notification | None | None | No new event |
| Unity presentation | ViewController | MainMenuView.Team.cs | Cached page references and viewport layout |
| Adapter/repository | Editor | MainMenuTeamBuilder.cs | Scoped prefab authoring |
| Reusable infrastructure | None | None | Foundation unchanged |

## State and persistence

Existing menu selection command path is unchanged. No save schema/version/migration or persistent Team state.

## UI, prefab, scene, and Inspector impact

Assets/Scenes/MainMenu.unity continues instantiating the direct-reference Assets/Prefabs/UI/MainMenuPage.prefab. MainMenuView owns the single Canvas, existing seven layers, safe-area layout and scene lifetime. Team remains under Content/Layers/Pages/SafeArea/PageContent/TeamContent; TeamTopBar is a decorative sibling under Pages/Background, behind shared HUD. No new Canvas, popup, Resources key or loader.

Reuse direct Sprites NavigationBase.png, Rank/HeaderEdge.png, Rank/TitlePlate.png, Rank/ArtworkFrame.png, Rank/RoundedMask.png, and Transition/Background.png under Assets/Sprites/UI/MainMenu. The supplied Team image is byte-identical to Transition/Background.png. Never regenerate or duplicate shared art/importers. Use existing rounded stencil mask and envelope fit to crop art inside frame.

Allowed changes: obsolete Team Heading replaced by TitlePlate and LockedContent; TeamTopBar added; two MainMenuView serialized refs, focused bind/render/layout hooks and rebuild hook. Preserve all unrelated authored transforms, texts, fitting settings, sprites, overrides and scene fields. MainMenuView owns display/hide/cleanup; repeat visits reuse the original children. Pages gates remain composed from settings/loading, decorative graphics do not raycast. No Stack/Replace changes. Builder verifies required art before saving; missing refs fail binding explicitly.

## Integrations and failure behavior

Offline static page. No SDK, consent, network, hot-update, cancellation or retries introduced. Existing settings/loading gates apply. Teardown destroys the menu-owned content with no external subscriptions.

## Performance considerations

All Sprites reused. Two cached RectTransform refs, no additional subscriptions or per-frame scans/lookups. Layout updates on existing viewport-change detection. Standard uGUI stencil mask only.

## Acceptance criteria

- [x] Supplied cleaning illustration framed and centered, correct Team/level-50 captions, MikadoBlack.
- [x] Header/title clear shared HUD; framed art fits both tested portrait viewports.
- [x] Team chrome hides on other tabs, Rank chrome remains independent; reopen reuses content.
- [x] Real pointer input reaches shared wallet/settings/navigation and respects modal gate.
- [x] Scoped prefab audit preserves unrelated authored values; compilation/conventions/regressions pass.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Project conventions | validate_game_foundation_project.py | Passed with 0 warnings |
| Compilation and prefab | Scoped builder, UiPrefabValidator and exact readback | TEAM_PAGE_BUILD_OK; Valid=True; 53/53 full EditMode passed; live readback passed, title/caption/art/mask/serialized bindings correct; Valid=True/Issues=0 |
| Runtime | Team pointer navigation, settings gate, wallet, reopen and tab isolation | 29/29 full PlayMode passed |
| Layout | 720x1560 and 1080x1920 rendered screenshots | Both rendered and visually inspected |
| Scope | YAML document comparison, hashes and guarded install | Three existing docs changed (Background children, TeamContent children, MainMenuView refs); only obsolete Team Heading removed; other original docs byte-identical. Guarded installation passed |
| Performance | Cached refs and scoped viewport layout review | Independent review passed; no subscriptions, per-frame scans or new Sprite assets |

## Definition of Done

- [x] Ownership and implemented files match.
- [x] All acceptance criteria have evidence.
- [x] Compile, tests and conventions pass.
- [x] Scoped backup/install and live readback complete.
- [x] Device notch/touch rendering remains explicitly unverified.

## Decision log

2026-11-19: User provided exact assets, captions and layout and requested production. Bounded fill of the existing Team tab. Use the cleaning image explicitly requested, rather than the Rank knitting scene pictured in the layout reference. Fresh APFS copy and baseline hashes protect the current project (no Git repository).

## Verification evidence

Evidence: /Users/zhangshuai/Documents/ChatGPT/Hunt/TeamUI/evidence. Preview: TeamUI/Team-720x1560.png and Team-1080x1920.png. The initial test failed on the missing framed preview; the implemented page passed the full 29-test PlayMode suite, including actual pointer wallet/settings/modal navigation and independent Rank/Team headers. Two portrait screenshots were inspected. All five supplied PNGs hash-match existing referenced production sprites; no new PNG or importer changes. Read-only independent code/spec review found no material issue.

Physical-device touch/notch rendering is unverified. Live checks and final install evidence follow.

## Installation and live verification

Installed 11 changed/new files into /Users/zhangshuai/Clutter Hunt with baseline conflict guards and byte verification. Backup: /Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-Team界面接入前备份.zip. Live Unity refreshed/compiled; execute_code readback confirmed Team, Unlocks at level 50, cleaning image path, 260-unit header, title position (0,-265), hidden rounded mask graphic and both serialized refs. Live UiPrefabValidator: Valid=True, Issues=0. Live error console: 0 entries. Live project convention validator: 0 warnings. Full staged regression: 53 EditMode and 29 PlayMode passed. Final installed file hashes match tested staged files. No new art, save schema, gameplay, scene or Foundation package changes. Physical-device rendering remains unverified; runtime screenshots come from the isolated Unity PlayMode run.
