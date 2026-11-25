# Victory dynamic rays

Verified in Unity Editor on2026-11-25. Gold rays flow at8degrees/sec within the existing upper semicircle; coin rays flow at−13degrees/sec. Alpha breathes smoothly between84%and100%of the authored alpha, with3.8s/2.9s periods. Mesh vertices animate; reward positions, sizes, colors, sorting and original art stay unchanged. Both Graphics reject raycasts.

The existing14victory regression cases passed on the same production code (job b24bb869834c4d63b08ba6f2fd75b626). The added test initially hit an ambiguous reflection overload; after test-only correction it passed separately (job76f9941b9251406daf2b942818b90cb2). Its checks cover timeScale0, angular/brightness changes, clipping, stable transforms, hidden/reopen lifecycle and a native screenshot. A subsequent broad retry was interrupted by domain reload and is not reported as passing. See verification.json for exact provenance.

Foundation validation and diff check pass; Console contains0errors in the final check. No prefab, scene, art, inspector or resource-key changes. Only the two visible small meshes tick; no per-frame resource loading or new Canvas. Physical-device/GPU profiling was not performed.

![Native settlement capture](settlement.png)
