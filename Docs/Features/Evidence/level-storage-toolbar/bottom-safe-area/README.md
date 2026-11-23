# Adaptive bottom layout evidence —2026-11-22

The reported iPhone12Pro1170x2532 had safeArea(0,102,1170,2289); original fixed-height toolbar ended about43physical pixels above bottom. Existing Toolbar.png also contains7transparent bottom texels in204height. The final footer uses physical viewport bounds for background and real safe bounds for interactive controls, with an opaque same-blue underlay behind original art.

Five controls occupy equal safe-area columns. Tray bottom follows the actual button-row top plus16canvas units. Board input follows count-badge/tray bounds; optional room lift is clipped to available play space, retaining bottom clearance and a24unit top-item tap margin. Level01 has no optional lift; Levels02–07 lift up to120units. Original art, encrypted placements and model rules are unchanged.

The four named PNGs are actual Simulator render targets at each device size, not upscaled normal Game View captures. Device bounds, bottom-pixel checks, real pointer stash picks and background/item UV agreement passed. To reproduce, capture-devices.cs invokes the existing Simulator profile selector, uses the main Simulator render target and normalizes Metal top-origin readback. The driver verifies Canvas.pixelRect matches device target; it restores device and save wiring. Runtime tests and QA use MemorySaveStore; the editor is restored to Level03/iPhone12Pro afterward.

QA uses Unity2022.3 [PlayModeView reference source](https://raw.githubusercontent.com/Unity-Technologies/UnityCsReference/2022.3/Editor/Mono/PlayModeView/PlayModeView.cs) to select the actual render view via SetFocus. Prior capture-driver attempts exposed main-window mismatch, a setter-only displayTexture property and inverted Metal readback; these were corrected in the QA harness. No production compiler/runtime errors remain.

See JSON test reports for red/green and final regression results, review.md, device-verification.txt, capture-manifest.json and source-hashes.json. iPhone12Pro-preview.png is a reduced viewing copy of the actual1170x2532capture. Mobile hardware was not exercised; verification uses Device Simulator and the Unity test runner.
