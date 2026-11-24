---
id: gameplay-notices
title: Readable English gameplay notices
status: Verified
owner: Project
created: 2026-11-23
updated: 2026-11-24
---

# Readable English gameplay notices

User request: translate the covered-item hint to natural English, enlarge the English text and use MikadoBlack consistently.

## Goal

Make covered-item feedback readable in natural English using the game’s MikadoBlack font.

## User-visible behavior

The shared Gameplay notice reads "Blocked! Clear the items on top first." for a covered tap. The same notice bar uses English for its existing startup, last-space and offline-ad hints, preventing mixed-language feedback. No gameplay, save, economy, scene, popup or item art changes.

## Ownership and architecture

FirstLevelView remains the scene-owned ViewController for presentation only. Its existing Hint under Safe Area/Layers/Toasts is reused, accepts no raycasts, adds no Canvas or resource load, and uses a 1.7-second unscaled deadline for the covered-item notice; other existing notices retain 2.7 seconds. It uses the shared direct-reference Assets/Art/Fonts/MikadoBlack.otf from Gameplay.interfaceFont. Enlarge the font25→32, the panel590×52→660×96, and the inner text630×86 with centered word wrapping; retain the current position and colors. All seven levels consume this shared scene/style. Owner disable/replay and popup suppression continue using existing lifecycle rules.

## Acceptance criteria

- Covered tap shows the exact English hint in MikadoBlack32, without collecting that covered item.
- Notice copy is English, wraps inside the enlarged panel and has no clipped glyphs on representative portrait sizes.
- No hint/panel Text or Graphic intercepts input; covered-item notice lasts 1.7 seconds; other notice deadlines and gameplay remain unchanged.
- Unity compilation, focused existing pickup/layout regressions, native font/text geometry readback and visual capture, and project validation pass.

## Verification matrix

Unity compile:0 errors. Existing focused PlayMode regressions2/2 passed (b48e9bfe005c40eea9f52950135c8d8c), covering actual lifted-board pickup/pan and English Mikado labels across all seven levels and two portrait sizes. Native covered-pointer check hit item185 in level3: remaining200 unchanged, exact English text, MikadoBlack32, preferred height42.66 within630×86, all five English notices fit, no raycast targets, original2.7-second expiry passed. Visual captured in Docs/Evidence/gameplay-notices/Blocked-English-Mikado32.png; runtime metrics and job recorded there. Project validator passes with the previously reviewed private Request ownership advisory. Shared Gameplay remains playable; no serialized scene/prefab/art changes.

## Out of scope

Full-menu/fallback-modal translation, gameplay rules, scene assets, save schemas, economy, new artwork and new UI resources.

## Definition of Done

- [x] English notice copy and MikadoBlack32 verified in shared Gameplay.
- [x] Covered input preserves board state; wrapped text stays inside the panel and does not intercept input.
- [x] Compilation, focused existing regressions, native visual check and project conventions pass.
- [x] Evidence recorded and temporary verification state restored.


## Covered notice duration revision (2026-11-24)

User requested 1.7 seconds for the covered-item text. Pass that duration only at the covered-pickup notice; the shared helper keeps a 2.7-second default for startup, last-space and offline feedback. Repeated covered clicks restart its 1.7-second deadline. No prefab, font, art or gameplay mutation.

Verification: Unity compiles with no errors after preserving the original Action<string> callback overload; the covered-pickup call explicitly selects 1.7 seconds and existing callers select the 2.7-second default. Existing real-pointer covered-item feedback/repeat/disable/replay regression passed 1/1 (job 2b58447aecae4452a9521397837411d2). The first run sampled zero shake displacement; unchanged rerun passed, so no shake implementation was altered for this duration-only request. Project validator passes with the existing private Request ownership advisory. No scene, prefab, art or tests changed.
