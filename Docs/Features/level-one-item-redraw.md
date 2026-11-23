---
id: level-one-item-redraw
title: Level 1 item artwork redraw
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-19
---

# Level 1 item artwork redraw

## Goal

Redraw all 24 distinct Level 1 item sprites using the supplied reference for clear outlines, rounded shading and material detail.

## User-visible behavior

Redesigned everyday objects keep their category, view, placement and original canvas dimensions and alpha padding. Pictures use European people and magazines use newly drawn cover/page imagery. Item text is omitted. All per-item final alpha contours are regenerated.

## Out of scope

Other level sprites, background and gameplay rules.

## Ownership and architecture

Existing Sprite assets keep their GUIDs and Level01 retains its scene bindings. Only the Level01 encrypted shape outlines are regenerated from final alpha. Existing level reader and geometry code consume the updated shapes. Placements, category counts, orders, scale, angles and level metadata are preserved. Artwork is generated with the built-in image tool and normalized to source canvas bounds. The scene-reference audit found no use of the 24 Level01 item GUIDs by Levels02–07.

## Acceptance criteria

- 24 individual RGBA PNGs retain exact source dimensions, categories and original asset GUIDs.
- New visible object shape drives the new click polygons.
- Scene preview and existing gameplay checks pass.

## Verification matrix

| Check | Evidence |
| --- | --- |
| Source and output | 24 distinct transparent PNGs inspected in a contact sheet and normalized to their original canvas and alpha bounds. Original Sprite metadata and GUIDs preserved. |
| Contours and placements | Unity alpha outlines rebuilt for all 24 shapes. Encrypted data readback passes validation. All 25 placements match the prior definition. Live readback confirms contour coordinates within source canvas bounds. |
| Runtime | 53/53 EditMode and24/24 PlayMode checks passed. Level 1 gameplay screenshot inspected. Live compilation and project convention validation passed, with zero Console errors. |

## Definition of Done

Inspect all sprites and the assembled scene, validate output and contours, run relevant Unity checks and convention validation, back up and install.

The built-in image generation tool produced these images. Generation references, raw output paths and per-item prompts are recorded in workspace Level01Redraw/generated-manifest.json. Final PNGs are in Level01Redraw/Generated and Assets/Sprites/Level01/Items. Background and runtime gameplay scripts were not modified. The native Editor bake tool regenerates outlines without a runtime performance change. Device display was not tested. Pre-install backup is ClutterHunt-第一关物品重绘前备份.zip in the workspace.
