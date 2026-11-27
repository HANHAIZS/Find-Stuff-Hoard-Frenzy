---
id: first-level-layered-courtyard
title: Layered34-item courtyard first level
status: Verified
owner: Project
created: 2026-11-25
updated: 2026-11-27
---

# Layered34-item courtyard first level

## Goal

Implement the approved messier courtyard concept as independent clickable objects in the actual shared Gameplay level1. Exact34items:4Balls and6each Paper Cups, Hats, Drink Cans, Snack Bags, Cushions.

## User-visible behavior

Use the newly approved compact courtyard background; retain HUD/tray/toolbar and later levels. Concentrate mixed props around bench, table and central foreground. Two interleaved layers plus localized third-layer overlaps, varied rotations/sideways poses, irregular edges and subtle contact shadows. Four familiar balls stay on top and fully accessible, teal236-6first in the existing4ball tutorial, which still runs on every first-level entry/restart. After tutorial, accessible active-category props reveal lower layers; a validated route must finish without filling the7slottray. Cups/Hats show0/6; Balls0/4; all6orders sum34. Victory/reward/Continue/replay/countdown semantics unchanged.

## Out of scope

Changing level2–7assets, shared gameplay rules, new categories, new tutorial behavior, new Canvas, flattened painted collectible background or rebuilding other scenes/UI. Concept furniture positions are not blindly copied: adapt item placements to the existing real background support surfaces.

## Ownership and architecture

LevelOneCourtyardBuilder owns authoring recipe, alpha-derived outlines, encrypted level1data and native LevelPresentation reference update. Reuse finished sprites by original resource ID; duplicate placements share one Sprite binding. Level1-owned alternate pose PNGs are authorized where rotation alone cannot achieve the reference perspective; preserve shared originals. Existing Commands/LevelSystem/BoardGeometry remain authoritative for pickup/coverage/stash/orders. A focused FirstLevelView shadow partial and texture-free Graphic may add noninteractive per-item contact shadows, hidden with each picked/removed item. No business/model writes in presentation.

## Assets, state and lifecycle

Existing authenticated Assets/Levels/Level01.bytes, Assets/Resources/Levels/Presentations/Level01.asset, approved replacement background Assets/Sprites/Level01/Courtyard.png. New pose Sprites under Assets/Sprites/Level01/CourtyardItems, direct referenced by presentation; no new Resources keys. Native Sprite imports and ScriptableObject writes only through Unity. Scene/other-level/shared Sprite hashes protected; backups outside Assets. No save/SDK/network/schema changes. Sprite lookup bindings are unique even if instances reuse one asset.

Contact shadows are Board/Pages children immediately below their own Sprite, zero raycasts/Canvas addition. They follow existing board zoom/position and disappear when pickup starts; rendering/cancellation/restart restores them from model state. Owner destroys the hierarchy. Runtime performs no per-frame texture processing/dependency loads. Missing required authoring art/invalid counts fail before writing.

## Acceptance criteria

- [x] Authenticated34placements/shapes, targets6/6/4/6/6/6and unique Sprite bindings.
- [x] Four balls are uncovered; enough real blocked props and a three-layer chain create meaningful layering.
- [x] Actual four-ball tutorial, covered-click feedback, full34pickup solve, stash-return, victory/replay/Continue pass.
- [x] Native portrait captures demonstrate clutter, original support surfaces and no HUD overlap.
- [x] Shared source item artwork, level2–7data/presentations and scenes unchanged by protected hash audit; first-level background is explicitly replaced by the approved compact revision.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Content/authentication | Native encrypted-data/counts/outline/bindings tests | Passed; see Docs/Evidence/first-level-layered-courtyard/verification.json |
| Rules | Coverage graph, ball accessibility, complete real-command solve route | Passed; see Docs/Evidence/first-level-layered-courtyard/verification.json |
| Runtime | Real pointer tutorials, full flow, hidden source/shadow lifecycle | Passed; see Docs/Evidence/first-level-layered-courtyard/verification.json |
| Visual | Native portrait screenshots with final art | Passed; see Docs/Evidence/first-level-layered-courtyard/verification.json |
| Scope | Protected source/scenes/level2–7hashes | Passed; see Docs/Evidence/first-level-layered-courtyard/verification.json |
| Conventions/compile | Validator and Console | Passed; see Docs/Evidence/first-level-layered-courtyard/verification.json |
| Device | Physical mobile/performance | Unverified |

## Definition of Done

- [x] Approved design implemented as actual independently collectable sprites.
- [x] Native verification, relevant regressions, review, evidence and limitations recorded.
- [x] Scoped Git commit preserves unrelated staged iOS files.

## Approved background revision

User rejected the broad paving and first generated draft with inconsistent floor elevations. Approved the second compact background on2026-11-25: all furniture on one level, straight table legs, no foreground stairs, larger bench/table, low right garden chest and close flower borders. Built-in imagegen source exec-54105e2d-94fc-406e-a51c-cfbe4c35bbce.png; final910×1728PNG replaces Courtyard.png preserving its meta/GUID. New independent-object coordinates must align with new support surfaces. The previous background backup remains outside Assets and in Git.

## Placement ownership

User briefly requested manual placement, then cancelled the proposed editing tool and explicitly asked the assistant to continue arranging. No manual authoring tool or draft format is added. Continue with the approved compact background and34independent props.

## Required physical support

Each prop belongs to exactly one support surface: bench seat, tabletop ellipse, chest lid, or paving. Authoring coordinates are opaque lower contact points derived from final rotated/scaled alpha outlines, not texture centers. Six bench props, four tabletop props, two chest-lid props and22floor props. Keep bench props above the seat lip, tabletop contact points inside its ellipse, lid props within the lid plane, and the floor pile left/in front of the chest instead of straddling its side. Contact shadows meet the lower opaque edge. No manual authoring tool is included.

## Final verification

16/16EditMode and27/27PlayMode passed. [Evidence and actual screenshots](../Evidence/first-level-layered-courtyard/README.md). Final physical support checks use true lowest contour points, full ground-hat contours and bench brim zones;17props initially blocked and a three-layer chain exists. Final targets6/6/4/6/6/6. Other levels/scenes are protected by828hashes; only user-approved first-level background changed. Physical devices remain unverified.

## Placement refinement —2026-11-26

Move the bench yellow cushion right on the existing seat, and gather the three outlying ground hats toward the central pile. Keep all Sprite sizes/angles, the other placements,34items, existing shadow following, and four-ball guide unchanged. Hats retain their full floor footprint without straddling a lower prop; update the authoring recipe and rebuild the authenticated Level01 data through Unity. Verify physical support, layering, ball access and the actual solve flow.

Final anchor changes in910×1728art coordinates (lower opaque contact, top-left origin): bench yellow cushion(210,787)→(250,775), upper white hat(625,1000)→(565,1000), ground straw hat(210,1160)→(285,1300), lower white hat(345,1390)→(395,1380). The cushion follows the seat plane after shifting right; all sizes/angles remain unchanged. Only the recipe and authenticated Level01.bytes change; no scene, presentation, Sprite or runtime script changes. Native support/hat-footprint/layering tests passed3/3 (job1b83d82419834c7ea6071ddfe015a2c0); actual34-item stash/win/replay/Continue PlayMode flow passed1/1 (job2fd447c9ac534d78ae1e6ada98dd3ff4). Foundation validation passed with its existing MenuNavigationSystem ownership warning. No added runtime work; physical device visual review remains with the user.


## Approved table composition replacement — 2026-11-27

This revision supersedes the historical 34-item bench/chest recipe above. Install the approved native Unity preview from `Previews/Level01Table/Spread/Unity-iPhone13-preview.jpg`: 965×1630 table-focused background, same existing Courtyard.png path and GUID, exactly 24 independently collectable items. Books5 / Clothes5 / Balls4 open first; Electronics5 / Snacks5 follow. Preserve the four original ball artworks, teal-first four-ball tutorial, sizes and fitted contact coordinates from preview-layout.txt, including the final modest left/right spread. Twenty props belong to the table, two to the chair seat, two balls to the floor; no prop straddles support surfaces. For the upright laptop only the keyboard/base contact footprint lies on the tabletop. Reuse existing finished Sprite references and alpha outlines; no runtime generator, new scene, placement tool or new loading path.

Authoring owner remains LevelOneCourtyardBuilder. Only first-level authenticated content, its LevelPresentation Sprite bindings, the existing background PNG, focused content tests and this spec change. Shared Gameplay hierarchy, HUD, countdown, tray, zoom, contact shadows, save/economy, levels2–7 and shared source Sprite files stay protected. Background/presentation are loaded through existing ResourcesLevelPresentationProvider with existing lifetime. No state/schema/SDK/network changes. Authoring rejects missing Sprites or inconsistent order counts. Fewer rendered collectible/shadow pairs (24 versus34); no new per-frame work.

Acceptance and verification for replacement:
- [x] Production PNG and all24 authored transforms match the approved native preview.
- [x] All table/chair outlines (laptop base exception) have real support, four balls are uncovered, real layered coverage exists.
- [x] Four-ball guide, full real-pointer solve, stash flights, victory/Continue and restart pass with new categories/counts.
- [x] Native iPhone11–14 captures and actual alpha bounds avoid screen cropping, order badges and stash tray.
- [x] Protected assets unchanged, Unity compiles, Foundation validator passes, scoped Git commit preserves unrelated staged work.

Physical-device visual/performance review remains unverified. Native evidence will be recorded under Docs/Evidence/first-level-table-courtyard.


Replacement verified: 18/18EditMode and20/20PlayMode pass. Exact authored transforms match the approved preview within0.001, native play-area RGB difference0.0089/255. [Production screenshots and evidence](../Evidence/first-level-table-courtyard/README.md). Protected1166assets unchanged; no new runtime script, scene or UI hierarchy changes. Foundation validator passes with existing ownership advisory; Console0errors.
