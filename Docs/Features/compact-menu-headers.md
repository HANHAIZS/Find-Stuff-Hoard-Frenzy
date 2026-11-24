---
id: compact-menu-headers
title: Shorter Team Rank and Levels headers
status: Verified
owner: Project
created: 2026-11-24
updated: 2026-11-24
---

# Compact menu headers

## Goal

Reduce the oversized blue top bars on Team, Rank and Levels, using a consistent compact layout.

## User-visible behavior

Reduce all three authored blue bar heights from 260 to 160 design units. Keep notch coverage through the existing safe-top-inset extension. Move each title plate upward by 100 units, preserving its size/font and overlap with the white rim. Move Rank/Team locked artwork groups and all seven level buttons upward by the same 100 units so their existing spacing to the title remains consistent. Other pages and the bottom navigation keep their current geometry.

## Ownership and architecture

Presentation-only authoring in the existing MainMenuPage prefab and its three scoped Editor builders. Existing MainMenuView Rank/Team/Levels layout code reads authored bar heights and extends only the background above the safe area; no runtime rule or mutation changes. No Commands, Models, Systems, saves, new assets, Canvas or Resources keys.

## UI and authoring impact

Assets/Prefabs/UI/MainMenuPage.prefab is edited only through Unity Editor Prefab APIs: three bar sizeDelta.y values, three title plate anchoredPosition.y values, two locked-group anchoredPosition.y values and seven level-entry anchoredPosition.y values. Keep all Sprite/font/Image/Button properties, references, masks, scales and hierarchy unchanged. Update MainMenuRankBuilder, MainMenuTeamBuilder and MainMenuLevelsBuilder defaults to match. Do not rerun the complete page/art builders, which would recreate unrelated content. Existing Popups/gates/lifecycle and hidden wallet behavior remain; title layout no longer reserves clearance for wallet groups that are hidden on these pages.

## Acceptance criteria

- [x] Three blue bars use 160 design units plus safe top inset, with matching upward title/content shift.
- [x] Titles remain within safe bounds; artwork and level buttons do not overlap titles or bottom navigation at both portrait ratios.
- [x] Existing page switching, level eligibility, HOME-only settings and hidden wallet controls work.
- [x] Native readback/scoped prefab audit, existing page tests, screenshots, compile and conventions pass.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Native authoring | Exact RectTransform readback and serialized document scope audit | Passed |
| Runtime | Existing Rank/Team/Levels layout and input tests at 720×1560 and 1080×1920 | Passed |
| Visuals | Final screenshots of all three pages | Passed |
| Project | Unity compile, validator and source diff | Passed |

## Out of scope

Shop/Home/gameplay headers, bottom navigation, new art, font sizes, body scaling rules, level unlock policy, gameplay, economy and save changes.

## Definition of Done

- [x] Scoped authoring and builder defaults agree.
- [x] Existing focused checks and visual/native review pass.
- [x] Evidence and device-check limits recorded; Git commit created.


## Verification evidence — 2026-11-24

- Native authoring/readback confirms Rank/Team/Levels bars 160, titles y=-165, Rank/Team body y=60, Levels rows -330/-510/-690/-870. The prefab serialized-document comparison shows exactly 15 existing RectTransform documents changed, zero added/removed; all Image/Button/Text components, hierarchy and serialized bindings are untouched. Only MainMenuPage.prefab changed; no scene, image or importer edits. All three Editor builders match final authoring. See [native audit](../Evidence/compact-menu-headers/native-audit.txt) and [scope audit](../Evidence/compact-menu-headers/prefab-scope-audit.json).
- Existing RankPagePlayModeTests, TeamPagePlayModeTests and LevelsHeaderPlayModeTests final 3/3 passed (job 7cb1a60e430046f2b6d4bb10e05497e8), exercising both 720×1560 and 1080×1920, page switching, title/body/button bounds, decoration raycast behavior, hidden wallet callbacks, level grid style and HOME-only settings reuse/gates. Old geometry assertions reserved space for the wallet that is hidden on these pages; they now check actual safe top and title/content separation. An initial leftover Team wallet-clearance assertion failed and was migrated; production geometry did not change after the first run.
- Visually inspected all three final pages; six captures archived here: [Team](../Evidence/compact-menu-headers/team-720x1560.png), [Rank](../Evidence/compact-menu-headers/rank-720x1560.png), [Levels](../Evidence/compact-menu-headers/levels-720x1560.png). Safe-top background extension and bottom navigation fitting continue to use the unchanged runtime layout implementation. Native Page validator Valid=True/Issues=0; Unity compiled with no new errors. Project validator passes with the existing MenuNavigationSystem.Request ownership warning; source diff check passes.
- No runtime allocation/update path was added: this change only adjusts authored geometry and cold Editor defaults. Tests use MemorySaveStore; real-player progress/wallet is unchanged. No physical-device sweep or Player-build test was performed; editor portrait/safe-bound checks cover the changed layout.
