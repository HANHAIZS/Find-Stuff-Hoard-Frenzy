# Shared Gameplay Scene Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use executing-plans to implement this plan task-by-task. User approved implementation in this session.

**Goal:** Run all seven existing levels through one Gameplay scene without changing art, economy, save data or interaction.

**Architecture:** A string-only Resources catalog resolves one validated presentation per level. MenuNavigationSystem owns a generation-tagged transaction, energy reservation and current/preparing content leases; FirstLevelView renders the prepared content and reports readiness. Existing scene gateway and QFramework command boundary remain.

**Tech Stack:** Unity 2022.3.62f3c1, C#, QFramework, Resources, Unity Test Framework.

**Spec:** Docs/Features/single-gameplay-scene.md

## Global Constraints

- Build Settings end at Startup/MainMenu/Gameplay; preserve old scene files for rollback.
- Preserve all existing PNG and seven encrypted bytes; native APIs only for serialized Unity assets.
- No Foundation/package, save schema, economy or new feature changes.
- CurrentLevel changes only on matching ready + scene completion; no all-level hard-reference catalog.
- Foreground timeout 30 seconds; invalid requests refund/release once; activated failures recover to menu.
- Reuse live Unity-bound feature branch; do not open a second Editor or duplicate art.

## Review Focus

- Same-level reload may acquire the same asset twice: refcount leases prevent premature release.
- Completion and view-ready may arrive in either order: both required with a matching generation.
- Abandoned scene operations cannot cancel: release activation and drain before recovery.
- Direct Gameplay play uses validated Editor preview; Player has no silent default level.
- Flow tests wait for a new generation; they must never load the destination on behalf of navigation.

### Task 1: Export independent validated level presentations

**Files:** Models/Levels/LevelPresentation*.cs, Editor/Levels/GameplaySceneMigration.cs, Tests/EditMode/LevelPresentationTests.cs, Resources/Levels assets.

**Interfaces:** Produces LevelPresentation.Validate(int) -> LevelDefinition; LevelPresentationCatalog.KeyFor(int) -> string. Export reuses all source references and validates every level before writing.

- [ ] Write asset-contract tests for seven IDs, exact sprite counts, authenticated definitions, next-level chain and missing/mismatched/duplicate resources.
- [ ] Run LevelPresentationTests and observe missing-assets failure.
- [ ] Implement models and native export, run export, read back all fields and compare source hashes.
- [ ] Run asset tests green and commit.

### Task 2: Implement resource leases and navigation handshake

**Files:** Utilities/Levels/LevelPresentationProvider.cs; Systems/Menu/MenuNavigationSystem*.cs; Models/Levels/LevelModel.cs; Commands/Menu/GameplaySceneCommands.cs; Architecture/ClutterHuntApp.cs; Tests/EditMode/GameplayNavigationTests.cs.

**Interfaces:** ILevelPresentationProvider.Prepare(int) -> ILevelPreparation; preparation exposes completion/content/error and disposable lease; navigation exposes PendingGeneration/PreparedContent, ReportReady/ReportFailure and Tick. CurrentLevel + ReadyGeneration commit only together.

- [ ] Write transaction tests for preparation failure/refund, both ready orderings, stale generation, duplicate requests, timeout/background pause and post-activation recovery.
- [ ] Observe RED, then implement provider/transaction and refcounted ownership.
- [ ] Drive timeouts from existing scene views; release old leases during controlled asynchronous transition cleanup.
- [ ] Verify transaction/provider tests and existing menu/startup tests; commit.

### Task 3: Bind shared Gameplay and adapt authoring tools

**Files:** FirstLevelView*.cs, MainMenuBuilder.cs, MainMenuFontSetup.cs, LevelOneCourtyardBuilder.cs, GameplaySceneMigration.cs; Scenes/Gameplay.unity; EditorBuildSettings via native API.

**Interfaces:** View consumes validated prepared presentation + generation, sends Ready/Failure commands. Explicit cached levelId and nextLevel replace scene-name identity. Editor preview defaults to 1.

- [ ] Write PlayMode fixture entering real shared Gameplay and checking level 1 and horizontal level 2 resources and readiness.
- [ ] Observe RED, implement bootstrap before BuildLayers and explicit identity in background/layout/victory/restart.
- [ ] Copy audited shared shell natively, remove per-level hard references, adapt builders to config/shared scene and converge Build Settings to three scenes.
- [ ] Run targeted real pickup/victory/reload and authoring idempotence checks; commit.

### Task 4: Migrate regressions and verify all seven levels

**Files:** Tests/EditMode and Tests/PlayMode scene consumers; Docs/Features and UiLayers.Project.

**Interfaces:** GameplayTestSupport.LoadLevel(n) is fixture setup only; WaitForLevelReady(level, afterGeneration) observes scene + identity + new generation + ready view + no Loading.

- [ ] Migrate fixture setup and fake gateways, preserving real button/command flow assertions.
- [ ] Run complete EditMode/PlayMode suites at portrait 720x1560; investigate all failures without weakening assertions.
- [ ] Verify seven presentations, source hashes, three build scenes and native runtime 12 iPhone 12/13/14 profiles; record Editor resource lifecycle/performance measurements.
- [ ] Run project validator, compiler/console audit and fresh-context whole-branch review; fix substantive findings with regression tests.
- [ ] Update verified evidence, retain rollback files, commit final changes and restore a clean usable Editor scene.
