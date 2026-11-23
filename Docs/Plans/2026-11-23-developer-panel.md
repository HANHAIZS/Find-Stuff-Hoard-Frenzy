# Minimal Developer Panel Implementation Plan

> Execute inline using executing-plans; user approved the seven-function design and requested implementation.

**Spec:** Docs/Features/developer-panel.md
**Goal:** Seven development-only actions through existing project Commands/Systems and shared Gameplay loading.
**Architecture:** Guarded global Controller + guarded coordinator/Commands, focused partial System extensions, transactional save bridge and generation-matched presentation events.
**Tech stack:** Unity2022.3,QFramework,uGUI,Foundation Save.

## Global constraints

Editor/Development only; no real-save mutations in QA; no new art/prefab/save schema; fixed coin1000 and energy1/cap5; current shared-scene transaction retained. Existing rules outside developer actions unchanged.

### Task 1: Guarded domain commands and save reset

- [x] Add failing contract/behavior tests for dev command registration, grant/persist/cap, unlock, forced-win consistency, reset confirmation/defaults/backups/rollback and no-charge navigation.
- [x] Observe RED, then add guarded coordinator/commands/events and partial System methods; add transactional reset helper and completion notice for menu recovery.
- [x] Run focused EditMode tests GREEN; record failures/rulings and commit.

Interfaces: DeveloperActionCommand(action,level), SetDeveloperPanelOpenCommand(bool), ConfirmDeveloperResetCommand(bool); menu guarded open/busy/confirmation/message fields; existing Systems cache dependencies; dev navigation calls common Begin without charge/progress lock.

### Task 2: Global panel and existing view integration

- [x] Add failing PlayMode global entry/pause/jump/restart/win/reset interaction tests.
- [x] Build one guarded persistent uGUI Controller with safe-area DEV/F9 entry, MikadoBlack font borrowed at scene bind, seven functions and confirmation; no Resources dev asset.
- [x] Bind existing gameplay/menu input gates and generation events; close business popups before debug navigation. Reject busy/loading duplicate requests.
- [x] Verify actual pointer flow, scene lifecycle, timer pause, all-level button mapping, and no false test loads after navigation; commit.

Interfaces: scene-bound guarded font/busy accessors; DeveloperLevelCompletedEvent(generation), DeveloperNavigationPreparingEvent; view lifecycle subscriptions.

### Task 3: Whole-feature verification

- [x] Full EditMode/PlayMode regression; font/actual-button native checks. iPhone safe-area sweep waived by user.
- [x] Build Development and non-development macOS players; inspect managed metadata to prove guarded types present/absent.
- [x] Project validator, fresh-context read-only whole-branch review, one focused fix pass for substantive findings.
- [x] Update feature/evidence, restore real save registration without changing actual balances/progress, commit clean branch.
