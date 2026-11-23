---
id: lanhu-editor-plugin
title: Install Lanhu Runtime Sync 1.0.10
status: Verified
owner: Project
created: 2026-11-21
updated: 2026-11-21
---

# Install Lanhu Runtime Sync 1.0.10

## Goal

Install the user-provided Lanhu plugin into Clutter Hunt as a pinned local UPM tarball, and verify package resolution, compilation and the Editor window without importing a design.

## User-visible behavior

- `Tools > Lanhu Runtime Sync` opens the design importer.
- The installed package is `io.github.nnbig.lanhu-for-unity` version `1.0.10`.
- Configure the importer Prefab output as `Assets/Prefabs/DesignImports/Lanhu`, a design draft directory.

## Out of scope

- Account login, Cookie capture, online design import, synchronization, generated assets, gameplay changes and vendor source patches.
- Foundation upgrades, Blender tools, automatic Git installation and source migration.

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| State mutation | None | Existing project Commands unchanged | No game-state changes |
| Observable or persistent state | None | Existing Models unchanged | No save changes |
| Shared project rules | None | Existing Systems unchanged | No dependency registration |
| One-shot notification | None | None | No project events |
| Unity presentation | External vendor | Lanhu Editor window | Not a gameplay Controller |
| Adapter or repository | External vendor | Packages/io.github.nnbig.lanhu-for-unity-1.0.10.tgz | Original package kept intact |
| Reusable infrastructure | None | Game Foundation unchanged | Design tools are separately managed |

## State and persistence

- Runtime state: unchanged; Runtime binding types are installed but no components are attached.
- Save schema/version/migration: None.
- State mutation path: None. Output-folder preference is stored by the vendor in local EditorPrefs, not game saves. Do not read or modify login credentials.

## UI, prefab, scene, and Inspector impact

- Existing scenes, prefabs, authored references and overrides are unchanged.
- No imported assets are created. Future Prefab drafts should use `Assets/Prefabs/DesignImports/Lanhu`; images and fonts require project-path review before an actual import because the original plugin defaults to `Assets/Sprites/<page>` and `Assets/Fonts`.
- Resources keys, runtime loading/cache/lifecycle, semantic UI layers, modal gates, popup residency and model deletion: not applicable to installation.
- Imported source UI is not production UI; future import/normalization must preserve Lanhu binding IDs and satisfy project resource/UI conventions.

## Integrations and failure behavior

- Bundle: `/Users/zhangshuai/Downloads/LanhuTool-1.0.10-Bundle.zip`.
- Tarball SHA-256: `1ad55e21916cfb9833ac80f49fcd8ff59543240ef247f8d7dd27bb370debc7c7`.
- All six bundle checksums and 38 source hashes match the supplied manifests; these verify internal consistency, not independent upstream provenance.
- Unity minimum declared by package: 2021.3; target Editor: 2022.3.62f3c1.
- Dependencies already resolved: Newtonsoft.Json 3.2.1, TextMeshPro 3.0.7, uGUI 1.0.0. Preserve these compatible versions.
- Cookie storage belongs to local EditorPrefs or LANHU_COOKIE; no authentication is required for installation and window validation.
- The vendor's daily update check only runs for Git installs, so local tarball installation does not enable that path.
- Offline: installation uses the supplied local package and existing cached dependencies; online Lanhu API behavior is outside this scope.
- Failure/rollback: preserve pre-install manifest and lock outside Assets; remove only the newly added Lanhu dependency/tarball on a package-induced failure, retaining unrelated existing dependencies. No design import is attempted.

## Performance considerations

- Editor import code is Editor-only. Runtime package contains passive binding components without Update loops; none are instantiated by this task. No measured device performance claim.

## Acceptance criteria

- [x] Unity reports the local Lanhu package as version 1.0.10.
- [x] Existing compatible dependency versions and Foundation packages are preserved.
- [x] Unity compiles the Editor and Runtime assemblies without new errors.
- [x] The Lanhu window opens with the configured draft output path.
- [x] No existing scenes, prefabs, project gameplay scripts or settings assets change.
- [x] Project convention validation is executed and any pre-existing issues are reported.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Project conventions | python3 Scripts/validate_game_foundation_project.py --project . | Passed; zero warnings |
| Unity compilation | Loaded vendor assemblies and error Console readback | Both Lanhu assemblies loaded; no compiler/reload pending; final Console error count 0 |
| Focused tests | Package/window smoke check; no new gameplay or duplicated vendor unit tests | Passed: version 1.0.10, LocalTarball source, one open window, busy=false |
| Runtime or asset behavior | Package info, window fields and protected-file hash comparison | 38 installed files exactly match tarball; 162 protected existing files unchanged; outputFolder read back as Assets/Prefabs/DesignImports/Lanhu |
| UI layers and authoring | No game UI or imported design changes | Not applicable |
| Performance | Editor/runtime source review | No Update loops in runtime binding components |

## Definition of Done

- [x] Ownership and QFramework boundaries preserved.
- [x] Acceptance criteria verified with fresh readback.
- [x] Package and compile checks pass; convention results recorded.
- [x] No scene or prefab modifications.
- [x] Online authentication/import limitation reported.
- [x] Status updated only when required evidence exists.

## Decision log

- 2026-11-21: User explicitly requested analysis and installation of the supplied plugin. Use original local UPM tarball to preserve version and avoid duplicate Assets installation. Do not import designs or modify vendor source as part of installation.


## Installation evidence

- Unity Package Manager returned version `1.0.10`, source `LocalTarball`. Manifest stores portable `file:io.github.nnbig.lanhu-for-unity-1.0.10.tgz`.
- Manifest and lock comparison: only the Lanhu dependency was added; all existing entries, including Foundation and dependency versions, are identical.
- `Tools/Lanhu Runtime Sync` exists and opens one window; actual private output field is `Assets/Prefabs/DesignImports/Lanhu`, busy=false. Previous local output preference was unset. No Cookie value was read or changed by verification code.
- Both vendor assemblies loaded after successful compilation. A transient MCP WebSocket warning occurred during domain reload; the connection recovered and subsequent package/window queries succeeded. Final Console error query returned 0 entries.
- All 38 installed package files match the supplied archive; all 162 pre-existing scene/prefab/settings/code/asmdef files retained their SHA-256 values.
- Before-install manifest, lock and protected-file hashes are kept under `/private/tmp/lanhu-install-review` for this session's recovery; the original Downloads bundle remains available.
- Online blueprints, credentials, real import/sync, font matching and import-output normalization remain outside this installation's acceptance scope. No PlayMode run is required because game behavior and assets were not changed.
