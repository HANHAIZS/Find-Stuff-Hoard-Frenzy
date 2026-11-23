# Generated bottom extensions —2026-11-22

The user requested natural continuation below the original Level02–07 pictures after the120unit upward shift exposed the clamped last row. Six final generated textures are under Assets/Art/Textures/Levels/BackgroundExtensions, with per-level first-use Materials under Assets/Resources/Materials/Levels and shared Assets/Art/Shaders/ExtendedLevelBackground.shader. FirstLevelView.Background.cs binds the authored material once; FirstLevelView.cs adds only that call. No scene/prefab, original Sprite/import, item geometry, UI position or PortraitScale change.

Built-in image_gen was used, with one generation per background and targeted refinements for bedroom/bakery; no CLI/API fallback. Exact prompts, references, native generated paths, final asset paths and hashes are in prompts.json and final-provenance.json. Five final bands are2172×724; bakery uses a1590×989 positioned outpaint and renders only the new lower4/7. Original six background hashes match the pre-change manifest. The cropped bakery guide was produced as a reference canvas from the original bottom384pixels plus a512pixel blank; the art itself was completed with image_gen.

Rendering leaves every valid original UV unchanged and uses generated pixels only below the old bottom edge. A24source-pixel transition lies wholly below that edge. Bilinear samples clamp to texel centers inside the selected new crop, so positioning context cannot reappear. The six authoring Materials are read-only borrowed resources; only the active level's material is loaded at view construction. No per-frame loads, property mutations, material instances, extra Canvas or additional UI raycast surface. Mipmaps are disabled; GPU memory/profiling was not measured.

Validation:
- Three initial tests failed before implementation. A second GPU crop regression observed1728source-context marker pixels before correction, then passed after source-crop sampling/texel-center correction.
- Four focused tests pass: real GPU original-region preservation/negative-UV variation; crop-context exclusion; all six bound materials/first-level exemption; missing-resource fallback/recovery.
- Full PlayMode79/79 passed,0 failed,189.52s, job a684fbb6afba4acfa694a9b8d4339480. Full EditMode84/84 passed,0 failed,2.88s, job783c2ada974b45e7aaf29accf848003f.
- Compile/console0 errors, shader compile0 errors, Python convention0 warnings. Both existing portrait-layout suites, pointer/pan, stash alignment, revive, energy, navigation and victory regressions pass.
- All six final scene previews were visually inspected. No stretched footer bands remain; source layout and fixed tray/tools are preserved. First level continues using the default UI material.

Fresh read-only review found no Critical or Important issues. Deferred minor: the resource-binding test writes full-resolution captures under /private/tmp on every run; future work should make these opt-in or separate evidence capture from ordinary tests. This affects test maintenance/disk use, not gameplay. Physical-device GPU/platform validation and profiling were not performed.
