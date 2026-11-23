---
id: levels-two-seven-compact-hud
title: Levels 2–7 header removal
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-19
---

# Levels 2–7 header removal

## Goal

Remove the game top bars in levels 2–7, matching the existing Level 1 game screen.

## User-visible behavior

Levels 1–7 use the established compact HUD: no header strip, room title or header Home icon. Order boxes and stash rise together by 92 design units to the Level 1 positions (orders694, stash544). Pickup destinations and board input boundary use the same existing offset. Bottom-right level settings remain available.

## Out of scope

Main-menu Levels header, new artwork, level data, scenes, prefab assets, gameplay rules, save data or settings redesign. Levels outside 1–7 retain existing behavior.

## Ownership and architecture

| Responsibility | Owner | Path | Notes |
| --- | --- | --- | --- |
| Unity presentation | ViewController | FirstLevelView.cs | Extend existing compact-HUD scene policy to levels1–7 |
| State mutation/model/system/event/utility | Existing project roles | Unchanged | No new state or business policy |
| Foundation | None | Unchanged | Project presentation only |

## State and persistence

No state/save version/migration changes. Existing Commands and scene navigation unchanged. Header removal omits its Home control as in Level1; no navigation redesign introduced.

## UI, prefab, scene, and Inspector impact

FirstLevelView creates HUD under the existing Safe Area/Layers/HUD, sharing the established Canvas, safe-area adapter and gates. This is runtime-generated presentation; no scene/prefab/asset or serialized Sprite/Inspector refs change. Existing header Sprite references retained for out-of-scope levels; no files deleted. No Resources loading/cache/lifetime changes. Header and title are not instantiated for levels1–7; scene-owned HUD lifecycle unchanged. Existing settings Replace popup, input gates and cleanup unchanged. One existing scene policy bool controls geometry, click boundary and pickup targets; no repeated searches/lookups introduced.

## Integrations and failure behavior

Offline; no SDK, consent, content update, retries or cancellation added. Existing invalid-level/resource failure behavior unchanged. Outside levels1–7 retains existing branch.

## Performance considerations

One scene-number check at Start; fewer generated UI objects. No new subscriptions or hot-path allocation.

## Acceptance criteria

- [x] Levels1–7 contain no HUD/Header, room title or header Home control.
- [x] Order boxes, stash and slots match Level1 positions; shared pickup/input offset retained.
- [x] Game settings still opens and closes through real pointer input on each level.
- [x] Level2 and Level7 rendered screenshots checked; Level1 preserved.
- [x] Full regressions, compile/conventions and guarded install pass.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Runtime | Scene entry1–7, absent header, positions and settings pointer interactions | Passed; evidence below |
| Visual | Level2/Level7 runtime screenshots | Passed; evidence below |
| Regression | Full EditMode and PlayMode | Passed; evidence below |
| Conventions | validate_game_foundation_project.py | Passed; evidence below |
| Scope/lifecycle/performance | Source diff/hash audit; no scene/assets changes | Passed; evidence below |

## Definition of Done

- [x] Ownership and scope match implementation.
- [x] Acceptance criteria verified.
- [x] Compile, full regressions and conventions pass.
- [x] Backup/install and live readback complete.
- [x] Physical-device notch/touch rendering remains unverified.

## Decision log

2026-11-19: User explicitly requests removing game top bars for levels2–7 with Level1 as reference. Reuse the complete existing compact layout so removed bars do not leave empty vertical space and interaction coordinates remain aligned. This does not change the main-menu Levels header just completed.

## Verification evidence

Initial focused test failed on Level2 still having HUD/Header. Extended compact scene policy passed full 30/30 PlayMode regression. Test enters every scene1–7, checks no Header and exact order/stash positions, then opens/closes settings with actual pointer input in each. Level01/02/07-Hud.png captured; Level02 and07 visually inspected with no room-name strip or HOME icon and intact compact HUD/settings. Shared existing offset still drives pickup destinations and board boundary; no separate coordinates introduced. Hash audit changes only FirstLevelView.cs, the updated existing runtime test and this new spec. All scene/prefab/art/level-data files unchanged. Evidence: /Users/zhangshuai/Documents/ChatGPT/Hunt/AllLevelsCompactHud/evidence.

## Installation and final checks

Human confirmed removal includes the top HOME icon. Installed three files with baseline guards and byte verification; backup: /Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-第2至7关顶栏删除前备份.zip. Full staged regressions: 30 PlayMode and 53 EditMode passed. Live Unity refreshed/compiled and returned compiling=False/updating=False with FirstLevelView.Start available; error console returned zero entries. Live project conventions passed with zero warnings. Exact installed hashes match the tested stage. Only shared presentation scene policy (levels1–7) changed, no asset/scene/save/Foundation changes or new performance work. Runtime screenshots/checks come from the exact installed-source isolated PlayMode run; physical-device rendering unverified.
