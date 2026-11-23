---
id: unused-assets-cleanup
title: Remove confirmed obsolete scenes and artwork
status: Verified
owner: Project
created: 2026-11-23
updated: 2026-11-23
---

# Confirmed unused assets cleanup

## Goal

Remove obsolete artwork and scenes after the shared Gameplay migration, preserving playable content and authoring inputs.

## User-visible behavior

Gameplay, seven per-level presentations, fonts, UI, Spine effects and save data remain unchanged. Only confirmed unused asset files and their Unity metadata are removed from Assets. The three current build scenes remain Startup/MainMenu/Gameplay.

## Out of scope

No art regeneration, atlas repacking, shared-asset relocation, Foundation/package changes, unused-code sweep, Resources migration or speculative removal of hidden/optional content. Historical verification records are retained. Earlier migration kept old scenes for rollback; the current explicit cleanup request authorizes their removal after backup.

## Ownership and architecture

This is an Editor/content maintenance task. AssetDatabase dependency graph, code/baker literal paths, dynamic directory inputs, Resources roots, project settings and YooAsset collectors determine protection. Every Resources asset and its dependency closure is retained, including optional popup and TMP defaults; project prefabs/configuration and active build scenes are roots. Lanhu atlas sources, third-party licenses and art generation inputs are protected. GameplaySceneMigration is reduced to current validation/build-list maintenance and no longer falls back to obsolete Level01–07 scenes. No gameplay state or architecture changes.

## Acceptance criteria

- Exact allowlist of9 obsolete scenes and47 unused images is backed up with .meta and hashes outside Assets before deletion; Git baseline is preserved.
- No surviving native serialized dependency or live runtime/Editor resource input references a removed asset.
- Seven level bytes/presentation files and all retained artwork hashes remain unchanged; no missing Sprite/material/prefab references.
- Three build scenes remain and content validation, compilation, existing EditMode/PlayMode regression and project convention checks pass.
- Clean working tree and an explicit deletion manifest/restore location are recorded.

## Verification matrix

Native AssetDatabase direct-dependency graph -> root/dependency closure -> reverse-reference and code-path audit -> ZIP integrity/hash audit -> native deletion -> retained hash/dependency audit -> seven-config readback -> Unity regression and project validator.

## Definition of Done

- [x] Pre-delete reference and authoring-input audit complete.
- [x] Allowlist ZIP and Git rollback point verified.
- [x] Native deletion and retired migration-tool update complete.
- [x] Retained hashes, current dependencies, seven configurations and full regressions pass.
- [x] Evidence saved and final commit clean.

## Maintenance note

Ignore Unity Test Runner’s timestamped root InitTestScene bootstrap files in Git so future temporary test scenes are not accidentally committed. This does not affect authored scenes under Assets/Scenes. Historical import_first_level.py mentions removed Study.jpg only as generated output, not an input; the active courtyard builder remains protected and unchanged.

## Final evidence

- Independently reviewed allowlist:9 obsolete scenes (Level01–07 and2 abandoned Test Runner scenes),47 unreferenced images,112 asset/meta files;1685328 source bytes removed.
- Verified external ZIP contains all112 files with matching SHA-256; rollback tagbefore-unused-assets-cleanup-2026-11-23 points to3d9b79d.
- Native deletion via AssetDatabase; serialized/GUID reverse audit has0 surviving references. Post-delete2071 serialized objects and3 current build scenes have0 missing references.608 retained asset hashes unchanged.
- Current presentation validation and shared-scene build-list maintenance succeed without legacy scenes; all7 level Sprite/placement counts unchanged.
- EditMode107/107 (92fdd21383be419abcd50238d0ea71d4); PlayMode99/99 (c8760c0cd45646fc9e15dfcb25ef97ad).
- Non-development StandaloneOSX build succeeded (build-ab945dc255),0 errors/0 warnings. Size307.12MiB is unchanged at displayed precision; cleanup reduces source clutter, not a measured package-size saving.
- Project validator passes with the already-reviewed private Request ownership advisory. Native Console reports0 errors. Independent review found no actionable issue. Full evidence and restore steps:Docs/Evidence/unused-assets-cleanup.
