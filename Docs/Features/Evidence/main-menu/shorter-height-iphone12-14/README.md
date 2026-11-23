# Shorter MainMenu navigation verification

2026-11-22: normal 128, selected 168 canvas units; previous preset 144/184. HOME start-button gap remains 21. Native authoring applied twice: bar=128, selected=168, edge=121.8, playY=189.

Existing focused PlayMode tests: 26 passed, zero failed/skipped. Includes actual EventSystem clicks, safe-area layouts, selected mesh crest and physical bottom paint. Convention validator passed with zero warnings. Unity console had zero errors.

Twelve iPhone 12/13/14 Simulator profiles passed dimensional checks, safe hit rectangles, all five wired tab callbacks with rapid retarget, and bottom pixel coverage. PNGs are native Simulator render targets with Metal row orientation normalized. Simulator evidence is not physical-device certification. Added device definitions and assumptions are documented in Assets/Settings/DeviceSimulator/iPhonePortrait.

Returned Editor to MainMenu Play Mode, iPhone 13 Pro Max, FileSaveStore; native runtime readback confirmed 128/168. Original art unchanged. Changes add no per-frame allocation or dependency lookup.
