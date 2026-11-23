---
id: level-one-hud
title: Level 1 header removal and storage layout
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-19
---

# Level 1 header removal and storage layout

## Goal

Free the upper space in Level 1 for the order boxes and stash.

## User-visible behavior

Level 1 omits the entire top bar and moves the order boxes and stash up 92 design units. The top box retains a 12.5-unit margin in the 720 × 1560 design. The other levels retain their existing HUD.

## Out of scope

Scene and sprite asset changes, other levels, navigation or settings redesign.

## Ownership and architecture

The existing FirstLevelView determines the layout by scene and shares the same offset for order and stash positions, pickup effects and the board input boundary. The shared navigation binding handles the absent header. Economy, save data and resource dependencies are unchanged.

## Acceptance criteria

- Level 1 has no header, title or header Home button.
- All order boxes, the stash tray and slots move together. Pickup destinations and the board boundary follow.
- Level 2 retains the header and original layout, and other levels use the same unchanged branch.

## Verification matrix

| Check | Evidence |
| --- | --- |
| Unity | 24/24 PlayMode tests passed. Live compile completed with no Console errors. Convention validator reported zero warnings. |
| Layout | Level 1 and 2 checked through scene entry, including boxes, stash and Level 2 Home interaction. Level 1 screenshot inspected in Unity. |

## Definition of Done

PlayMode regression and project validator pass, visual layout is inspected and the result is installed.
