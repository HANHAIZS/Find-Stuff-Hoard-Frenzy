# Extra room lift for Levels02–07

The user requested all gameplay room pictures except Level01 move upward, keeping tray and tools at the bottom. Additional120 canvas units were chosen and stated in chat. Background and items move together; existing safe-area layout keeps tray, tools, settings and orders fixed.

Production changes: PortraitScale.cs adds a cached additionalRoomLift to its existing outline-based translation; FirstLevelView.StorageHud.cs passes the level number once. No scene/prefab/artwork, gameplay data, persistence or resource-loading changes. No recurring dependency lookup, allocation or additional Canvas; one addition during actual layout refresh.

Evidence:
- New layout test observed RED on Level02 at720×1560 (81.84753 actual versus201.84750 required). After implementation, both targeted tests pass.
- All seven scenes at720×1560 and1080×1920 pass actual Room baseline+120 checks, with Level01 remaining at80. Bottom tray/tool/gear offsets remain176/16/48 relative to the safe bottom. Background UV maps the same board coordinates before and after pan without vertical drift.
- Real EventSystem pointer pickups and drag checks pass in Levels02/07. Full existing item-outline clearance, tray-cell, settings, quit, revive, energy, victory and navigation regressions pass.
- Full PlayMode75/75 passed,0 failed,181.54s, job b52ce1672856437781f99a3e2656b74e. EditMode84/84 passed,0 failed,2.80s, job59e61ba963c54bbdb108c0c507501347. Console0 errors; project conventions0 warnings.
- Four final review PNGs show Levels02/07 at both sizes after basket entrance animations have settled; PNG dimensions were checked from the file headers. Temporary Game View sizes were removed and original size/clean Level02 restored.

No physical-device safe-area or GPU profiling run was performed. The existing layout test captures for all14 combinations remain in /private/tmp/non-first-level-lift/captures.
