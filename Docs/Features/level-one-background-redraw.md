---
id: level-one-background-redraw
title: Level 1 illustrated background redraw
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-19
---

# Level 1 background redraw

## Goal

Match the newly redrawn items with a brighter, clearly outlined cottage study background.

## User-visible behavior

The background uses clear brown contours, soft volume, warm oak grain and woven chair upholstery, with the original furniture arrangement and perspective. Final asset dimensions are 1033 × 1560.

## Out of scope

Level placements, gameplay, HUD and other scenes.

## Ownership and architecture

Replace the directly bound Assets/Sprites/Level01/Study.jpg while preserving its meta/GUID. The scene reference audit found this Sprite only in Level01. Existing background layout and rendering consume the replacement image. No scripts or encrypted data change. Generation prompt and built-in tool source path are recorded in Level01Background/generation.json.

## Acceptance criteria

- Final dimensions and Sprite reference are preserved.
- Desk, chair and shelf still align with item placement in the scene.
- No extra loose objects or UI are embedded.

## Verification matrix

| Check | Evidence |
| --- | --- |
| Image | Source and generated image inspected, target dimensions normalized. |
| Scene | Existing focused two-scene HUD/layout test passed (1/1). Combined Level 1 screenshot inspected for desk, shelf, and chair alignment. |
| Conventions | Project validator passed with zero warnings. File dimensions are 1033 × 1560 and image/importer bytes match the Unity-tested clone. Live Editor MCP readback could not finish because its session stopped responding. |

## Definition of Done

Inspect the combined scene, pass the focused existing layout check and project validation, preserve the source meta and back up the original before installation.

Original background backed up in workspace ClutterHunt-第一关背景重绘前备份.zip. Final background in Level01Background/Study.jpg; generated source and prompt in generation.json. This is an Editor-verified asset change. Physical device rendering was not tested.

The live editor transport showed keepalive/socket errors during the final readback attempts. Installation is verified by matching image and metadata bytes to the tested clone. This does not constitute a live Console check.
