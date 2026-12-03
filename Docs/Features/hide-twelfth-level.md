---
id: hide-twelfth-level
title: Hide level12 and resume at first level
status: Verified
owner: Project
created: 2026-12-03
updated: 2026-12-03
---
## Goal
Hide level12 from normal navigation and DEV selection, preserve its resources, and fulfill the user's retained request to restart progress from level1.
## User-visible behavior
Playable catalog contains levels1–11; level11 is terminal. Level12 cannot be requested through normal or developer navigation. Main menu resumes at Level1. Preserve wallet, energy and settings.
## Ownership and architecture
Existing LevelCatalog is the gameplay bound. Existing light LevelPresentationCatalog and level11 nextLevel are maintained through Unity Editor APIs. Existing ProgressRepository and ProgressSystem reload maintain save integrity and observable UI updates. No Foundation changes or new runtime services.
## State and persistence
Back up current primary and backup progress files outside Assets; reset only progress to0 with existing authenticated save service, preserving save schema/version and all other save files. Preserve level12 artwork, bytes and presentation as hidden content.
## UI, prefab, scene, and Inspector impact
No prefab/scene/layout changes. Catalog remains at Levels/LevelPresentationCatalog; existing direct dependencies and GUIDs preserved. DEV derives entries from catalog count.
## Out of scope
No removal of level12 resources, no global developer-panel behavior changes, no wallet reset, publishing or builds.
## Acceptance criteria
- [x] LevelCatalog.Count=11, catalog.Validate passes, level12 lookup absent.
- [x] All presentations1–11 validate; level11 nextLevel=0; level12 resources retained.
- [x] Existing catalog/presentation regression tests pass and compilation succeeds.
- [x] Progress primary and backup0, normal target1, non-progress saves unchanged.
## Verification matrix
Use existing HobbyRoomFourthLevelTests catalog regression and LevelPresentationTests; native asset readback and progress envelope/UI readback; project convention validation.
## Performance considerations
Constant-bound and light catalog update only; no new runtime allocation or polling.
## Definition of Done
Required local checks pass; physical-device builds are not changed by this local operation.

## Verification evidence
2026-12-03: Six existing catalog, authenticated-level and migration assertions pass. Native resources1–11 validate, catalog lookup12 is absent, level11 nextLevel0, and hidden level12 presentation retained. A fresh Play session from Startup reached MainMenu with completedThrough0 and button Level1; primary and backup progress checksums verified0 after stopping. Four non-progress save files unchanged. Project convention gate passes with one existing ownership warning. Original progress backups are under workspace HideLevel12/ProgressBeforeReset-20261203. No content resource deletion.
