---
id: storage-full-failure-import
title: Import storage-full failure popup artwork from Lanhu
status: Verified
owner: Project
created: 2026-11-21
updated: 2026-11-21
---

# Import storage-full failure popup artwork from Lanhu

## Goal

Import the user-selected Out of Space failure design as a reusable Lanhu source Prefab draft, matching the supplied screenshot without adding game behavior.

## User-visible behavior

- The Lanhu page `格子满失败` (image ID `8df7cf42-9202-43e7-992a-bfdf59988a19`) is imported into the Project as a Prefab draft.
- Preserve the blue/gold panel, red close art, broom, English captions and 900-coin button artwork.
- The Lanhu response contains layer metadata but zero exported layer images. Use the vendor's whole-page cover fallback to preserve appearance, retaining node bindings. This is not an independently editable or interactive production popup.

## Out of scope

- Storage-full failure rules, clearing three items, reviving, spending 900 coins, close actions, gameplay pause, routing or scene integration.
- New production popup loading keys, modifications to existing scenes/prefabs, source redesign, automatic image generation or Blender.
- Upstream Lanhu slice creation and production normalization. These require a separate integration scope when usable individual source assets are available.

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| State mutation | None | Existing Commands unchanged | No game state writes |
| Observable/persistent state | None | Existing Models unchanged | No save changes |
| Shared rules | None | Existing Systems unchanged | No new registrations |
| One-shot notification | None | None | No game events |
| Unity presentation | Project design draft | Assets/Prefabs/DesignImports/Lanhu/StorageFullFailureImport.prefab | Vendor source Canvas/Page/bindings preserved |
| Adapter/repository | External Lanhu plugin | Existing pinned UPM installation | No package patches |
| Reusable infrastructure | None | Foundation unchanged | No shared framework change |

## State and persistence

- No runtime state or save schema/version/migration changes.
- Credentials remain in the plugin's existing local session. Never serialize or output Cookie values.
- Stable project/image/node IDs and source provenance remain in vendor binding components; asset moves update LastAssetPath through the vendor API.

## UI, prefab, scene, and Inspector impact

- Final draft: `Assets/Prefabs/DesignImports/Lanhu/StorageFullFailureImport.prefab`.
- Extracted cover Sprite: `Assets/Sprites/UI/Lanhu/StorageFullFailure/`; preserve import type and GUID when moving from the vendor's default temporary page directory using AssetDatabase.MoveAsset.
- The draft uses direct Sprite references, has no Resources key and is not loaded at startup. No instances are left in the active scene; temporary preview instances are cleaned up.
- UI layer contract: read UiLayers.md / UiLayers.Project.md / UiAuthoring.md. This is a source draft, not mounted under Popups; no production input/sorting host is introduced.
- Keep vendor Canvas/Page/node hierarchy and synchronization IDs; do not apply the Figma normalizer to an unmounted Lanhu source draft.
- All existing scenes, prefabs, gameplay scripts, settings assets, authored button properties and references are protected. Existing MainMenu scene started clean.
- Future production popup should use `Assets/Resources/Prefabs/UI/Popups`, lazy loading and the existing Popups owner, but implementation is outside this import.

## Integrations and failure behavior

- Team `9d40d1c1-cee6-4b2d-b445-c1d23183e149`, project `b5e1a772-e29b-44ec-8014-c9460acec678`.
- Source thumbnail metadata: 330 x 717; actual imported artboard and cover: 1320 x 2868; 4 text nodes, 5 hidden nodes, 0 exported images. Source cover was visually checked against the user screenshot.
- Source warns of 3 negative frame dimensions normalized by the vendor; retain this as a limitation of metadata-only nodes.
- Use CoverFallback=true, PromptOnMissingLayerImages=false, InstantiateInScene=false, DeleteMissingNodes=false and SkipHiddenNodes=true.
- On network/auth/import failure, keep the existing scene and source files intact, report the plugin error, and retain only intentional draft assets. No game gates or saves are changed.
- Cookie expiry requires local reauthentication; no credential handling in project files.

## Required importer prerequisite

- First import failed in `TMP_Settings.defaultFontAsset`: the project has no TMP Essential Resources. Install the official `TMP Essential Resources.unitypackage` from the already installed TextMeshPro 3.0.7 package, without examples/extras.
- Move only this newly imported third-party tree with Unity APIs to `Assets/Art/ThirdParty/TextMeshPro`; Resources-relative keys remain unchanged. Readback identifies EmojiOne as a Default texture (not a Sprite). Keep it under `Assets/Art/ThirdParty/TextMeshPro/Sprites`; preserve the original import type and references. No existing project fonts/assets are replaced.
- Default font serves metadata-only hidden TMP nodes; matching source font is not needed for the visible cover image. Record any vendor font warnings explicitly.

## Performance considerations

- No gameplay Update loops, listeners or startup hard references are added.
- One cover texture is expected. Inspect actual texture dimensions, compression, mipmaps and read/write flags; do not infer resident memory savings from disk size.

## Acceptance criteria

- [x] Correct Lanhu page and visual design confirmed.
- [x] Draft Prefab and Sprite exist at project-conforming paths with preserved source IDs and valid references.
- [x] Whole-page fallback and lack of editable sliced controls explicitly recorded.
- [x] Imported visual checked and source dimensions/properties read back through Unity APIs.
- [x] Active scene stays clean; existing protected files unchanged.
- [x] Unity has no new compilation errors and project convention validation passes.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Conventions | python3 Scripts/validate_game_foundation_project.py --project . | Passed with zero warnings |
| Compile | Editor readiness and fresh Console error query | No compilation pending; final fresh Console query: 0 error entries |
| Focused tests | Asset import/reference/visual smoke checks; no gameplay code changed | Passed; no PlayMode game-flow run required for this draft-only import |
| Asset behavior | Prefab hierarchy, binding IDs, Sprite/texture settings and visual preview | 18 unique bindings; correct image ID; no missing scripts; cover bytes match source; isolated 660x1434 preview visually checked |
| UI layers/runtime lifecycle | No production mount; temporary preview cleaned up | MainMenu remains clean, no scene instance added; preview scene closed |
| Performance | Texture settings and absence of runtime integration | 1320x2868 Sprite, compressed, max size 4096, mipmaps=false, read/write=false; no startup or gameplay references |

## Definition of Done

- [x] Ownership and QFramework boundary preserved.
- [x] Accepted design imported with verified asset paths and bindings.
- [x] Existing scene/prefab/script assets preserved.
- [x] Convention and compile/readback checks pass.
- [x] Visual verification and limitations recorded; no production interaction claim.
- [x] Status updated only after import acceptance evidence exists.

## Decision log

- 2026-11-21: User identified the screenshot as the storage-full failure popup and explicitly requested import. Scope is importing the supplied design with the existing plugin, not designing new behavior. The zero-slice source requires the plugin's visual cover fallback.


## Verification evidence

- Draft: `Assets/Prefabs/DesignImports/Lanhu/StorageFullFailureImport.prefab`; Sprite: `Assets/Sprites/UI/Lanhu/StorageFullFailure/Cover.png`.
- Root `StorageFullFailureImport` retains the vendor page `格子满失败`, ScreenSpaceOverlay source Canvas and 1320x2868 reference resolution. This standalone source Canvas is not mounted into game UI.
- All 18 binding IDs are unique; project/image IDs match the selected source. Prefab and Sprite GUIDs survived moves; the cover binding path was updated through SetImageSource.
- Four TMP metadata text components have valid fonts and are disabled in cover fallback; visible text remains part of the original image. The source font MikadoBlack is absent, so hidden metadata uses LiberationSans SDF. No visible text substitution occurred.
- Cover source has no alpha channel; the original black background is preserved. There are no independently editable/clickable close or purchase controls in this source draft. The plugin also reports three negative source frames normalized in metadata.
- The plugin-generated text material is under `Assets/Art/DesignImports/Lanhu/StorageFullFailure/TMP Materials`. Official TMP Essential Resources live under `Assets/Art/ThirdParty/TextMeshPro`, retaining Resources-relative keys; Examples & Extras were not imported.
- All 162 pre-existing protected scene/prefab/settings/script/asmdef files retained their original hashes. The importer temporarily marked MainMenu dirty with only a new zero Canvas-size override; verified working-copy comparison identified that exact difference, and the unchanged original scene was reloaded without saving.
- Two temporary-preview diagnostic errors concerned releasing a RenderTexture while still assigned to the preview camera. The temporary script now detaches the target before release. Diagnostic logs were archived outside Assets; a clean final preview run produced zero Console errors. No plugin or gameplay source patch was needed.
- Final convention check passed with zero warnings. New asset files including metadata: 89, primarily official TMP prerequisites. No existing Unity asset file changed.
- Rendered preview: [preview.png](Evidence/storage-full-failure-import/preview.png). Session diagnostics and before/after hashes are under `/private/tmp/lanhu-storage-full-import`; login credentials are not included.
- Runtime failure/revive/coin-spend/close behavior, production popup validation and device testing remain outside this import-only task.
