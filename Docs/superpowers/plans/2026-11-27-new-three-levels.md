# New Three Levels Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Insert the delivery as levels 1–3 and retain the original seven as 4–10.
**Architecture:** Project-owned JSON conversion feeds the existing encrypted LevelDefinition and Resources presentation leases. Optional layout and duration metadata preserves legacy rendering. A v1→v2 progress migration resets only progression once.
**Tech Stack:** Unity 2022.3.62f3c1, C#, QFramework, Game Foundation Save, uGUI, native AssetDatabase.
**Spec:** Docs/Features/new-three-levels.md

## Global Constraints
- Preserve exact item transforms, per-instance storageType and order sequence, including repeated categories; user-approved first-level exceptions scale cup placements17/36 by0.22 and peel40 by0.25.
- New budgets 180/240/240; existing budgets 900. Background3 only 1.15.
- Reset only level progress once; retain coins, energy, settings and future-save protection.
- Never text-edit native assets; preserve original Resources paths/GUIDs.
- No Blender, generated art, Foundation edits, quality changes or commits.

## Review Focus
- Reused sprite with different storageType: create shape per (sprite,type).
- Old corrupt/future progress: never overwrite; valid v1 migration writes v2 once.
- Old first-level visual policies must follow new4 rather than new1.
- New square artwork must clear HUD at both tall and short portrait aspect ratios.
- Rerunning importer must not shift old assets a second time or change source data.

### Task 1: Contracts and progress migration
Files: LevelDefinition.cs, LevelModel.cs, LevelCatalog.cs, ProgressRepository.cs; Tests/EditMode/NewThreeLevelTests.cs.
- [x] Add red tests asserting Count==10, duration override/fallback and v1-only reset with other slots unchanged.
- [x] Run focused EditMode tests, record expected failures.
- [x] Add optional timeLimitSeconds/artworkSize/backgroundScale/fitArtwork metadata; LevelModel uses positive authored time. Add LegacyNumber(int level) mapping 4–10 to1–7. Use ISaveMigration 1→2 validating completedThrough before returning zero; preserve future envelope protection.
- [x] Run focused tests and existing MainMenuTests.

### Task 2: Deterministic content conversion and catalog
Files: Editor/Levels/ThreeLevelImportBuilder.cs, LevelPresentation.cs, GameplaySceneMigration.cs, LevelOneCourtyardBuilder.cs, LevelCategoryNames.cs; supplier PNG/data and native new presentations.
- [x] Extract only supplier PNGs/JSON; retain original metadata/source audit externally.
- [x] Convert placement order, transforms and colliderPoints exactly; key shapes by sprite/type; build English order labels without de-duplication.
- [x] Configure Sprite import and create/update encrypted definitions and presentations with AssetDatabase. Map catalog ids1–3 to new keys and4–10 to original keys; update old levelId/nextLevel only. Validate source counts and order inventories before save.
- [x] Verify original encrypted byte hashes, exact converted coordinates/types, independent background metadata, full catalog and idempotent rerun.

### Task 3: Runtime portrait fit and tutorial relocation
Files: FirstLevelView.cs, FirstLevelView.Background.cs, FirstLevelView.CourtyardShadows.cs, FirstLevelView.StorageHud.cs, FirstLevelView.Tutorial.cs, PortraitScale.cs plus SquareArtwork partial, LevelSystem.cs.
- [x] Fill the full viewport with the original background RawImage and world-aligned UVs. Fit vertical item bounds below stable basket parents and above the tray; explore horizontally. Keep HUD720×1560 and backgroundScale out of item world poses.
- [x] Preserve old rendering; courtyard shadows only LegacyNumber==1 and lift only legacy>1. Extend lock policy to Count10.
- [x] Remove four-ball guide entry; keep pinch guide on level2 only.
- [x] Verify both portrait ratios, item/background alignment, no initial occlusion and original4/5 layouts.

### Task 4: Regression and final review
Files: affected EditMode/PlayMode fixtures, Docs/Features/Evidence/new-three-levels, feature spec and progress ledger.
- [x] Update legacy-specific fixtures to request their shifted identity while preserving original data paths; add tests for new data and runtime boundaries.
- [x] Run compilation, focused EditMode/PlayMode tests and project validator. Capture native asset/runtime evidence and portrait screenshots; stop Play Mode.
- [x] Request independent whole-change review; address findings and rerun relevant checks. Record remaining physical-device checks; only mark Verified when evidence supports it.
