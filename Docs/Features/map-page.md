---
id: map-page
title: Twenty-level themed Map page
status: Verified
owner: Project
created: 2026-11-25
updated: 2026-11-25
---

# Twenty-level themed Map page

## Goal

Replace the visible Levels page and navigation caption with Map. Approved design: a vertically scrollable themed-card stack, current map toward bottom, later maps above. Each map covers20levels; completed count within a map is clamped0–20 from cached ProgressModel.CompletedThrough. Initial focus follows the current map; returning to the tab restores current focus, while live updates preserve a user's scroll unless the current map changes. Existing7levels yield at most7/20 naturally; no invented gameplay levels, save migration or new level selection.

## User-visible behavior

Cards:1–20 House and Yard;21–40 Garage and Tools;41–60 Kitchen and Baking;61–80 Living Room and Leisure;81–100 Beach and Bay;101–120 Patio and Garden. The user excludes only the malformed park export; do not import it or generate a substitute. Source order is artboard8 left→right, top→bottom after the supplied first map. First card uses supplied messy image before20completions and clean image after. Future art remains its original monochrome export; active/current header/frame use gold/orange and unopened cards gray. Later maps have no supplied clean/color alternatives, so retain their original art when unlocked/completed. Progress bar appears for unlocked cards, including20/20 on completed ones. Use supplied progress trough/fill. Titles and counts use MikadoBlack. Map cards display progress only; HOME still enters the playable level.

## Out of scope

No new playable levels, park import, generated substitute art, direct map-card game entry, new save schema, unrelated page redesign or UI package changes.

## Ownership and architecture

MainMenuView.Levels owns cached presentation bindings and ScrollRect layout under existing Pages/SafeArea/PageContent/LevelsContent. Retain MenuTab.Levels numeric4 and internal hierarchy names to preserve authored references and routing; only visible captions change. Existing MainMenuView owns progress subscription and loading/modal input gates. Read-only arithmetic stays in presentation helper; all gameplay/save writes remain existing Commands. No second architecture, popup, Canvas or new input gate.

Direct-reference source sprites:Assets/Sprites/UI/MainMenu/Map. Existing MainMenu.prefab is patched through scoped Editor builder; remove only7obsolete level-entry objects, replace page body with ScrollRect/viewport/content/cards, update two captions and clear obsolete button bindings. Preserve other pages, navigation sizing, settings/wallet, fonts, transitions, and scene/prefab overrides. Builder must reproduce the final page on regeneration. No runtime Lanhu dependency or per-frame Resources loading. Missing map art fails authoring before replacing production prefab; offline runtime uses packaged sprites. Source downloads and backups stay outside Assets, provenance records exclude credentials.

## Acceptance criteria

- [x] Exact source ordering and supplied PNG reuse; prefab hierarchy/read-back and UI validator.
- [x]0/7/19/20/21/40/120count boundaries, first-map clean switch, future status, and current focus.
- [x] Vertical drag/scroll works with fixed title/navigation, preserves modal gates and avoids gameplay entry.
- [x] Two portrait layouts and resize, reopen and progress updates; no duplicate callbacks or recreated cards.
- [x] HOME navigation/energy and existing tab/settings regressions, Unity compile, conventions and scoped Git commit.

## Performance and limits

Six authored cards, one ScrollRect/RectMask2D; no per-frame list building or resource lookup. Reflow only on viewport changes; render on progress changes. Direct-reference textures load with the existing menu prefab. Import UI sprites at1024max/bilinear/mipmap-off; validate visible quality. Physical-device GPU/memory profiling is not part of Editor acceptance.

## Verification matrix

| Boundary | Evidence | Status |
| --- | --- | --- |
| Progress and image state | MapPagePlayModeTests boundaries and sprite readback | Passed |
| Layout/input/lifecycle | Native portrait captures, viewport bounds, scroll and reopen | Passed |
| Regression | HOME start, energy shortage, navigation and modal tests | Passed |
| Assets | Original supplied/export hashes; native builder and prefab validator | Passed |
| Completion | Convention validation, console and read-only review | Passed |

## Definition of Done

All acceptance checks above pass with recorded evidence; source assets are traced; no unresolved important review finding; scoped Git commit leaves existing unrelated iOS changes untouched. Editor verification does not claim physical-device profiling.


## Final evidence

[Verification record](../Evidence/map-page/README.md), [source hashes](../Evidence/map-page/source-audit.json), [native scope audit](../Evidence/map-page/prefab-audit.json). Final11focused PlayMode cases passed; native UI validator0issues; convention check passes with existing Request advisory. Test-framework teardown exception is recorded separately. Read-only review approved. Two portrait17/20captures and first-map20/20clean capture reviewed. Runtime files:MainMenuView.cs and MainMenuView.Levels.cs; authoring:MainMenuBuilder.cs and MainMenuLevelsBuilder.cs. Only MainMenuPage.prefab serialized structure changes. No Inspector assignments remain. Existing staged iOS settings/evidence are outside this commit. Physical-device/GPU checks remain unperformed.


## Ribbon title styling

Match the supplied House and Yard reference with larger MikadoBlack lettering, a higher center line and a shallow arch following the ribbon. Apply the typography to each map title. Fit longer names on one line within the ribbon. Reduce the gap between cards to keep the upcoming title readable in the tall portrait layout. Author through the existing menu builder and patch only the existing ribbon title objects. Verify the visible text at both existing portrait sizes and validate the prefab.

Verified in Unity at 720 × 1560 and 1080 × 1920. All four focused PlayMode tests passed (job `5f1c15ceb98e4ba386f930bb34938ea3`). Native prefab validation reported zero issues. The House and Yard title renders at size 56 with an authored baseline offset of 38. The curve runs before the outline and rebuilds with the existing text mesh. No new assets or Inspector assignments are required.


## Rounded ribbon edge (2026-11-26)

User close-up requests the reference rounded brown edge without the stepped/doubled appearance. Current Ribbon/Name has four-diagonal Outline after MapRibbonTitleCurve, not duplicate Text. Replace legacy shadow/outline effects on all6ribbon names with one24sample circular stroke(radius4.5, warm brown RGB178/75/4), zero directional offset. Preserve white glyphs, Mikado font sizes/fit, transforms, arch, card spacing/progress and all other text. Extract the already-verified Shop circular-stroke mesh implementation into a shared abstract presentation helper; retain ShopTitleOutline type/GUID and its exact radius6/color#041D6D. Map curve runs before new edge. Existing scoped native title authoring updates only effects; full rebuild shares same style. Verify all6names have no legacy Shadows, one curve plus one edge, arch/fit/captures/progress/scroll; rerun Shop stroke tests to protect shared implementation. No business/save/layout changes or Update callback.

Verified2026-11-26: first regression detected legacy diagonal Outline. Final6/6PlayMode cases passed (job `4461ef6b7dfc44dfbeffab348bdc4035`), covering all6titles, preserved one-line fit/curve,720/1080captures, Map progress/scroll and Shop circular stroke/header. Native prefab patch audited: only6edge components replaced, with no caption/font/transform/layout changes. Scoped ApplyRibbonEdges avoids recalculating typography; original full-builder typography entry remains. Actual720Map screenshot reviewed: rounded brown stroke, no angular duplicate-looking corners. Console0errors, native validator0issues and foundation/source checks pass (existing ownership advisory). Shared stroke has no frame callback and reuses buffers; physical devices were not tested. [Evidence](../Evidence/map-rounded-title-edge/verification.json).
