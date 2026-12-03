---
id: developer-panel
title: Minimal global developer panel
status: Verified
owner: Project
created: 2026-11-23
updated: 2026-11-30
---

# Minimal global developer panel

## Goal

Implement the user-approved seven-function testing panel across MainMenu and Gameplay, only in Editor/Development Build.

## User-visible behavior

- The on-screen DEV button and F9 open the global panel in the Editor and Development Builds. The button is at the upper left on MainMenu and the upper right during gameplay. The entry is hidden during loading, on the Startup screen, and during the victory celebration. English MikadoBlack controls: +1,000 Coins; +1 Energy (cap5); Win Level; Reset Save; Restart Level; Unlock All Levels; Play Level01–N (currently01–07).
- Grants save immediately. Win completes board/orders/stash consistently, records normal victory progress, uses existing time/star rules and two-stage victory presentation. Repeat win is rejected.
- Restart/Play use the shared Gameplay transaction without energy charge; Play bypasses progress lock but does not itself alter progress. Catalog entries determine buttons. Win/Restart disabled outside a ready gameplay round.
- Unlock advances playable progress to the final configured level using the current completedThrough schema (at leastN−1, never regressing an existing completion).
- Reset Save requires confirmation, resets progress0/wallet1600+5/deadline0/settings true, removes old backups, then returns to MainMenu. Only the three project save slots are affected. Cancel makes no change.
- Opening blocks underlying UI/board/keyboard interaction and pauses round time; closing restores existing modal/pause policy and consumes that frame for underlying Escape handlers. Loading disables actions. Navigation actions dismiss existing business popups before reloading; wallet actions keep panel open.

## Out of scope

No additional cheats, diagnostics dashboards, editable quantities, art changes, save version change, separate architecture or Foundation edits. No real-user save modification during agent QA: reset/grant verification uses MemorySaveStore or isolated temporary FileSaveStore only.

## Ownership and architecture

Commands own all input/state mutations; a project DeveloperToolsSystem coordinates cached Wallet/Progress/Settings/Level/MenuNavigation systems. Guarded partials add narrowly scoped dev methods; LevelModel completes all remaining flags/orders consistently. A guarded DeveloperSaveTransaction utility snapshots/replaces three known slots and rolls back on failure before models reload. A scene-generation event refreshes only the matching FirstLevelView after forced win.

One guarded DontDestroyOnLoad DeveloperPanelView (Controller) owns a development-only Canvas/sorting order32000 and a full-screen Blockers-style input shield; it binds cached dependencies on scene initialization, borrows existing MikadoBlack via current scene references and creates no production Resources asset. The collapsed DEV button alone accepts raycasts. No second Architecture and no production Canvas or cheat classes. Bootstrap, Commands, Models fields, Systems/utility/events/view are wrapped in UNITY_EDITOR || DEVELOPMENT_BUILD. Release assembly/build inspection must verify their absence.

## State and persistence

Existing game save keys/version1 are retained: clutter-hunt-progress, clutter-hunt-wallet, clutter-hunt-settings. Save reset stages valid default envelopes, captures primary/backup data, removes both old copies and writes defaults. Failure reports error and restores snapshots where storage allows; in-memory models are not reset on failed replacement. A backup-only snapshot may be promoted to primary during rollback because ISaveStore cannot create a backup-only state; content is preserved. Navigation is admitted before destructive reset IO, so unavailable/failed scene admission never clears saves. No permanent input lock on failure/host destruction.

## UI, prefab, scene, and Inspector impact

No authored scene/prefab/art edits; debug UI is code-built only in eligible builds, with one persistent owner. Existing menu/gameplay views subscribe to the guarded input gate and forced-win/popup-dismiss events, unregister on teardown, and retain existing UI layer policy. Global view rebinds after scene changes and duplicate bootstrap is prevented. Safe-area fitting supports phone portrait layouts and F9 keyboard use. View font access is guarded; no dev prefab in Resources that could retain missing release scripts.

## Integrations and failure behavior

No network/SDK changes. Existing resource validation, request generation, scene/view handshake, timeout/recovery and content cleanup remain authoritative for debug scene jumps. Debug requests never reserve energy, including failure paths. Reentrancy and loading gates reject duplicate actions. Reset write failure rolls back snapshots and returns a visible error rather than false success.

## Acceptance criteria

- [x] All seven approved functions work, including cap/overflow, locked/zero-energy jump, same-level restart, actual victory presentation and saved progress.
- [x] Reset confirmation/cancel, defaults, backup deletion and IO-failure rollback pass in isolated stores.
- [x] Global single instance, F9/DEV entry, pause/input shield, modal dismissal, scene transitions and no duplicate/stale callbacks pass.
- [x] Existing gameplay/economy/UI tests remain green.
- [x] Development build includes usable panel; non-development Player assembly contains no panel/cheat types.

## Verification matrix

EditMode command/persistence tests with controlled scene/provider/store/clock; PlayMode actual buttons, victory/next/restart/jumps/reset and scene lifecycle in MemorySaveStore; portrait UI/font/hit checks; full regression; development and release builds with managed assembly type inspection; project validator and independent whole-branch review.

## Definition of Done

- [x] Source/asset ownership and all compile guards verified.
- [x] Meaningful RED→GREEN command and lifecycle regressions pass.
- [x] Full regression, Player build boundaries, native UI checks and independent review pass.
- [x] Documentation/evidence committed; editor production save registration restored.

## Verified evidence and user-directed scope

Full114EditMode+104PlayMode passed. Development/release macOS builds succeeded with0errors/0warnings; managed metadata shows developer types/fields/methods present only in development. Actual pointer/layout/font screenshot and fresh-context review passed. Details: [verification](../Evidence/developer-panel/verification.md). User explicitly waived iPhone safe-area/device-profile checks for this personal developer panel on2026-11-23; no such sweep was run.

## Gameplay header alignment —2026-11-26

During Gameplay only, the existing DEV entry moves to the safe upper-right in a90×28header slot, preserving its caption/font, actions, keyboard access and input gating. MainMenu retains the original upper-left entry. No developer window redesign or additional device polish is introduced.

Verification: DEV gameplay interaction/pause/victory regression passed (job44f3a614a88d42fca524adad1113c1de); shared header checks passed on15iPhone11–14Simulator configurations and all7levels (job71d594f236ce401182d096785193fb78). MainMenu entry placement remains unchanged.

## 2026-11-27 export identity update

Set PlayerSettings product name to exactly Find Stuff: Hoard Frenzy and version to exactly1.0.1. Import the supplied opaque1254px square ICON.png at Assets/Art/AppIcon/ICON.png as a normal texture and assign it to all iOS platform icon slots plus the default application icon. Unity generates the required native sizes; preserve original source pixels. Hide only the developer touch entry; retain F9 and all existing diagnostic tools for Editor/Development. Export a non-Development iOS Xcode ZIP using com.room.diy.design. No new Canvas, save mutation, resource key, scene/prefab edit or Foundation change. Verification: native settings/icon-slot readback, hidden entry before/after Update, Unity release export and generated asset-catalog/plist inspection.

Verification completed: hidden-entry PlayMode case1/1 passed (job50c2d205b78d4b2cbecc82a7f65efacb); native export0errors/0warnings (build-3194fddf09). Exported plist confirms exact display name and1.0.1;4main-target configurations confirmcom.room.diy.design. All19generated icon images exist;1024marketing icon is opaque. Source icon bytes match the supplied file; release IL2CPP output contains0DeveloperPanelView references. Convention validator passes with the pre-existing ownership advisory. Evidence: Docs/Evidence/app-identity-1.0.1/verification.json. Xcode archive/IPA generation and physical-device installation are outside this export delivery.

## Restore the global DEV entry — 2026-11-30

Restore the existing runtime button on MainMenu and ready Gameplay. The existing view and safe-area layout own visibility and placement. Loading, busy state and developer actions keep their existing guards. Editor and Development Build are the enabled configurations. Verify actual pointer opening and closing in both scenes and the single shared owner.

Local verification passed in job `f72f88a3ec734bedb12d3813985cde46`. The same DEV view opened and closed from actual pointer input on MainMenu and Gameplay. The existing gameplay input gate released on host disable. No Player export was part of this change.
