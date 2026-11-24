---
id: apk-legacy-ui-removal
title: Remove five APK-derived legacy UI sprites
status: Verified
owner: Project
created: 2026-11-24
updated: 2026-11-24
---

# Remove five APK-derived legacy UI sprites

## Goal

Delete exactly Assets/Sprites/Level01/{Header,OrderBox,Victory,Failure,Video}.png and their metadata, as explicitly selected by the user after the APK audit.

## User-visible behavior

Current compact gameplay HUD and production result popups retain their artwork, transforms and interactions. Legacy fallback screens remain functional using solid-color cards, text and the existing modal instead of these images.

## Out of scope

Do not remove the 11-4 hat, level definitions, current popup art, other sprites or historical evidence. No art generation, scene restructuring, save changes or Foundation changes.

## Ownership and architecture

Project presentation maintenance in FirstLevelView. Remove five obsolete serialized Sprite fields; clear their scene bindings through Unity SerializedObject before field removal. No Command/Model/System/Event/Utility or architecture changes. The historical Python importer must no longer recreate the five selected UI sprites. Existing cached dependencies and all state mutation paths are preserved.

## State and persistence

No state, save version, economy, progression or timing changes. Verification uses existing isolated MemorySaveStore test fixtures.

## UI, scene, Inspector and lifecycle

Gameplay.unity / FirstLevelView is the only serialized reference owner found by the GUID audit. Five selected bindings may change; all other authored data and resources are protected. Native scene API edits and AssetDatabase.DeleteAsset only. Removed sprites are direct references, not Resources keys. Existing Pages/HUD and Popups hosts, Replace semantics, input gates, lazy popup loading, reuse and owner cleanup remain unchanged. Legacy header/order cards use solid fills, video decoration uses AD text, and generic result modal omits its optional artwork. Missing production popup fallback must still show text and actions. No additional Canvas or sorting owner.

## Dependency audit and recovery

Pre-delete GUID scan found only five Gameplay scene fields. Runtime code references those fields in legacy HUD and fallback results; Scripts/import_first_level.py recreates all five and must be updated. No other current native prefab/configuration references or Resources string loads found. External verified ZIP (including metadata, original Gameplay scene and changed sources): /Users/zhangshuai/Documents/ChatGPT/Hunt/APKResourceAudit/legacy-ui-removal/before-removal.zip. Git baseline: 8584d81. Historical audit and prior cleanup records remain immutable.

## Failure and performance

Production popup missing-resource paths continue through the existing text/action modal. No SDK, network, offline, hot-update or allocation-path changes; five scene-linked textures are removed. Do not claim a measured build-size or device-memory reduction.

## Acceptance criteria

- [x] Exactly five selected PNGs and their metadata removed through native APIs.
- [x] Removed GUIDs and obsolete serialized fields have no surviving scene/prefab/configuration or runtime/importer references.
- [x] All other Assets files remain byte-identical except FirstLevelView.cs and the five selected Gameplay bindings.
- [x] Current HUD, first-level items, victory/failure popups and text-only missing-resource fallback remain usable.
- [x] Convention check, Unity compilation, dependency readback and focused existing PlayMode regression pass.

## Verification matrix

| Boundary | Required evidence | Result |
| --- | --- | --- |
| Recovery | External ZIP entries and SHA-256 verified | 13 files verified before mutation |
| Assets | Native deletion and reverse dependency audit | 5 assets deleted; 0 references |
| Protected data | Retained hashes and exact scene diff | 1865 unchanged asset hashes; scene diff confined to selected fields and existing default key serialization |
| Runtime | First-level playthrough, normal victory/storage-full, missing victory/time popup fallback | 4/4 focused PlayMode tests passed |
| Conventions and compile | Project validator and Unity Console | Validator passes with existing ownership advisory; compilation has no errors |

## Definition of Done

- [x] User-selected scope, references, importer and backup audited.
- [x] Native removal and focused fallback changes complete.
- [x] Protected content, scene data and missing-reference verification pass.
- [x] Focused runtime and convention/compile checks pass.
- [x] Evidence and Git commit recorded.

## Final evidence

See Docs/Evidence/apk-legacy-ui-removal/verification.json, backup-manifest.json and protected-content-verification.json. Native API readback: 0 references to the five deleted assets, 0 missing references among 11 Gameplay components. All seven encrypted level files and presentation assets, the hat used in the courtyard, current popup prefabs/art and unrelated UI remain byte-identical. The changed scene removes five bindings; native serialization also writes the already-existing countdownHudResource/timeExpiredResource default keys with their unchanged values. Source review confirms the only remaining QFramework dependency lookups in the changed controller are its cached Start initialization.

The Test Framework emitted a post-run NullReferenceException in PlaymodeLauncher.BackgroundWatcher.OnPlayModeStateChanged (package 1.1.33, line113) while leaving Play Mode after all four tests passed; its stack does not involve game code. This tooling exception is recorded separately and no entirely-empty-Console claim is made. No iPhone layout or build-size claim is required for this asset-only boundary; authored layout is unchanged. No new tests mirror the removal; existing playthrough/failure/fallback regressions cover the affected paths.
