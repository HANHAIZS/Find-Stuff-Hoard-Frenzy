# Storage-full revival Implementation Plan

> **For agentic workers:** Use executing-plans to implement this plan task-by-task.

**Goal:** Spend 900 coins once to return the first three stash items to their original board locations and resume the failed round; Close returns home without reviving.
**Architecture:** Extend the existing LevelModel/LevelSystem and WalletSystem behind a QFramework Command. Add one focused FirstLevelView partial and one reusable production Popup controller/prefab, retaining the existing Canvas, Popups router and lifecycle.
**Tech Stack:** Unity 2022.3, C#, uGUI, QFramework, Game Foundation UI/Save, NUnit/Unity Test Framework.
**Spec:** Docs/Features/storage-full-revive.md.

## Global constraints

- 900 coins; insufficient balance opens Shop directly and preserves failed-round state.
- Restore exactly the first three stash IDs; no new round, energy spend, order reset or camera movement.
- New popup Resources key Prefabs/UI/Popups/StorageFullFailurePopup; no independent Canvas.
- Do not modify the imported draft, game Foundation packages, or Unity YAML as text.
- No Git repository exists; keep pre-edit backups outside Assets instead of creating a worktree or committing.

## Review focus

- A second or reentrant purchase must not double-spend; test a coin-value observer attempting another purchase.
- Non-full or winning failures must not allow revival; test all rejected statuses.
- Close must navigate home while LevelStatus remains Failed and coins remain unchanged.
- Animation closure and loading must retain input gates, including direct stale button invocation.
- Missing resource and repeated full failures must preserve state and allow fallback/reuse respectively.

### Task 1: State and persistence

Files: LevelModel.cs, LevelSystem.cs, WalletSystem.cs; new Commands/Levels/ReviveFromStorageFullCommand.cs; new EditMode/StorageFullReviveTests.cs.
Interface: ReviveFromStorageFullCommand : AbstractCommand<bool>; LevelSystem.CanReviveFromStorageFull and ReviveFromStorageFull(); WalletSystem.TrySpendCoins(int).
- [x] Write real isolated architecture tests against the Command using in-memory SaveStore and a nine-item independent board fixture.
- [x] Run StorageFullReviveTests through Unity MCP run_tests EditMode and observe missing-command assertion failures.
- [x] Add guarded restoration and wallet spend; retain the original placement transforms and order arrays.
- [x] Run focused tests, including exact 899/900 boundary, persistence and observer reentrancy.

### Task 2: Popup, scene integration and lifecycle

Files: new ViewControllers/Levels/StorageFullFailurePopupView.cs, FirstLevelView.StorageFullFailure.cs; focused edits in FirstLevelView.cs, Settings.cs and Quit.cs; new production Prefab built through Unity APIs; new PlayMode/StorageFullRevivePlayModeTests.cs.
Interface: Popup.Initialize(onClosed, revive, home), Open(object), Close(), IsOpen, ResourceKey; owner TryOpenStorageFullFailure and scoped lifecycle helpers.
- [x] Write PlayMode tests creating a real level with a consistent full stash, invoking the normal pickup-finish path and clicking via EventSystem raycasts; run red before UI implementation.
- [x] Add the production Popup using DimBackground/PopupContent with the existing Sprite and aligned transparent Buttons.
- [x] Add command-forwarding view callbacks and a first-use/reused popup owner; route only full-stash failure from ShowResult and preserve the old failure fallback.
- [x] Verify insufficient-balance Shop navigation, Close home, repeat use, loading and owner disable. Check two portrait layouts/captures.

### Task 3: Verification and review

- [x] Run project convention validation and dependency-lookup audit.
- [x] Run focused tests and complete existing EditMode/PlayMode suites, recording exact counts and named failures.
- [x] Request fresh focused review with before-file backups and this spec; resolve important findings.
- [x] Record evidence in Feature Spec, update UI layer adoption, leave the editor on the original scene without saved test-state changes.

Completed: 74/74 EditMode and 63/63 PlayMode; independent review findings reproduced and corrected; no Git repository, no commit step applies.
