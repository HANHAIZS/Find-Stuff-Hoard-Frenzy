# iPhone11UI and icon clearance verification

The matrix now contains15portrait Simulator choices: three iPhone11models plus the original twelve iPhone12/13/14variants. Pro/ProMax profiles are Editor-only UI inputs using installed XS/XSMax safe-rectangle geometry. Runtime still reads actual Screen.safeArea; it has no model-name branches.

Normal navigation remains128canvas units, selected crest168. The icon content top inset is12instead of4units, giving visible separation from the upper white rim; hit rectangles and border geometry are unchanged. The established low gameplay circles retain center/majority hit-area safety, white-rim center alignment and physical-floor/tray checks.

Native three-device sweep passed: five main pages, Shop/Map scroll top and bottom, eight popup families, celebration/settlement phases, all seven gameplay HUDs, both guides and Startup. Popup prefabs are layout fixtures shown on the existing menu Canvas with no-op action callbacks; their gameplay/economy flows are covered by separate tests. Guides are captured and required to be visible, while their gesture/collection behavior is tested separately. The existing twelve profiles have final Home geometry/captures plus wired five-tab switching; this does not mean every popup was rerun on all twelve. [Exact results](verification.json), [native report](native-sweep.txt), [capture manifest](capture-manifest.json).

43UI regression tests and19combined EditMode tests passed. The independent offline audit confirms all84new-device captures have their expected pixel sizes and the observed simulated safe rectangles match the selected three model inputs: [audit](independent-capture-audit.json). Original twelve .device/.meta hashes are unchanged. All original authored popup art/colors, scenes, prefabs and gameplay footer positions remain unchanged by this UI update.

- [iPhone11overview](AppleiPhone11-overview.jpg), [Home](AppleiPhone11-Home.jpg), [Gameplay1](AppleiPhone11-Gameplay1.jpg).
- [iPhone11Pro overview](AppleiPhone11Pro-overview.jpg).
- [iPhone11ProMax overview](AppleiPhone11ProMax-overview.jpg).

Independent code review approved with no important defects. Minor deferred: the native capture test checks RenderTexture against Simulator targetSize but does not contain a second independent per-model expected-input assertion; current-run independent offline dimension/safe-rect audit supplies that cross-check. A future CI-only assertion remains a small test-hardening follow-up.

Physical devices, exact UIKit corner/gesture behavior and Player performance remain unverified. The internal Developer panel is excluded from safe-area polish by prior user request. A preexisting Unity Test Framework1.1.33 teardown exception at PlaymodeLauncher.cs:113 was observed after passing PlayMode tests; no new project compilation errors were found. Convention validation passes with the existing nested Request/System ownership heuristic warning. No Inspector setup is needed.

## Additional complete-suite check

The full PlayMode batch ran158cases:157passed; the courtyard full-flow case stalled on an incidental GameView end-of-frame screenshot while the editor was unfocused, then hit pointer suppression after focus restoration. Removed that screenshot side effect from the business test and made render focus explicit; the same bottom-HUD/courtyard context group then passed9/9, including the full34pickup/win/replay/Continue case. Dedicated Simulator screenshots remain in their own fixture and set render focus before capture. The entire158case batch was not repeated after this test-only correction. Exact jobs are in verification.json.
