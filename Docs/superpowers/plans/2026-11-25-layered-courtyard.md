# Layered Courtyard Implementation Plan

> For agentic workers: execute inline with executing-plans; one final independent review.

**Goal:** Implement the approved34-item messy first-level layout with4clear tutorial balls.
**Architecture:** Preserve QFramework rules and existing Gameplay scene. Author level1data through the project builder and native Unity, reuse unique Sprite bindings, add only view-owned noninteractive shadows.
**Tech Stack:** Unity2022.3, C#, native Editor APIs, built-in imagegen for alternate pose PNGs.
**Spec:** Docs/Features/first-level-layered-courtyard.md

## Global constraints

-34objects:6cups/6hats/4balls/6cans/6snacks/6cushions; opening order59,11,236.
- Do not alter later-level shared art, gameplay rules, scenes, live save or unrelated staged files.
- No Blender; serialized asset mutations only through native Unity.

## Review focus

1. Repeated Sprite instances must not duplicate presentation dictionary names.
2. Tutorial balls stay pickable while mixed stacks have a finite reachable solve path.
3. Shadows do not intercept clicks, survive pickups or leak across replay/disable.
4. Bounds stay within playable band as portrait safe fitting changes.
5. Alternate pose outlines match final pixels; source assets and other levels remain intact.

## Tasks

- [x] Update/add content/layered tests; observe old24-item content failure.
- [x] Audit existing art; create only needed level1pose variants with imagegen and preserve originals.
- [x] Author34recipe and6/6/4/6/6/6targets, distinct Sprite bindings, run native builder.
- [x] Implement local contact-shadow lifecycle, verify with real rendering and pickup.
- [x] Tune placements using native geometry/coverage/solve diagnostics and screenshots.
- [x] Update affected count fixtures; run content, tutorial, full flow and representative portrait regression tests.
- [x] Review, verify protected hashes, record evidence, scoped commit and report.

## Execution ledger

Ruling: work in the live Unity project checkout on codex/developer-panel. Existing MCP Editor is bound to this project and Unity serialized mutations/PlayMode evidence require that instance. An extra worktree would not be the user’s current project. Preserve original3staged iOS changes and use commit --only for this feature.

Ruling: replace the first-level courtyard background after the user rejected its empty composition and explicitly approved the corrected compact image. This supersedes the original background-preservation constraint only for Courtyard.png; all shared art and other levels remain protected. Cost if wrong: revert the background/recipe together from Git.

Verification so far: old-content test failed34vs24; shadow test failed34vs0 before implementation. Initial14EditMode passed; after crop/fixture correction, focused full34pointer solve + four-ball tutorial passed2/2 on old background. Reverify against approved replacement.

User cancelled the proposed manual-placement tool before implementation and asked for automatic arrangement to continue. Removed its unimplemented test; no tool or authoring-draft dependency will ship.

Final review: Important actual lowest contour point of bench bolster lay9pixels beyond the seat although its bounding-box midpoint passed. Native red tests6642992d1b7e46e5ad611006dfef649e reproduced this and the floor-hat partial support issue. Moved bolster into seat, moved bench hats fully inward, moved floor hats to clear paving and strengthened actual bottom-contour/brim assertions. Table packets now render below cans, preserving natural depth and two initially available stash candidates. Audio fixture updated for the genuine six-can replacement-order target.

Task completion:16/16EditMode (b62e29411721493fb285063940e6df8c) and27/27PlayMode (476d5cb92e414acb8208b484e81c36fe); final native screenshots and828protected hashes recorded. Final review Important fixed via real-contour/brim RED→GREEN; no deferred minors. No manual-placement tool shipped. Further user requests add iPhone11UI coverage and navigation icon clearance, tracked separately.
