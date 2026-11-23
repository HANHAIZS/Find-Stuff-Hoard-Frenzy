# Courtyard Cleanup — Unity import evidence

2026-11-23. Approved first-level courtyard concept implemented as real independent items, not a flattened screenshot.

- Level01 retains scene GUID and progression identity; FirstLevelView.study points directly to Assets/Sprites/Level01/Courtyard.png. Background source is the approved clean 910×1729 courtyard PNG.
- 24 independent image/item instances, 24 alpha-derived shapes, 6 orders targeting4each. Opening: Paper Cups/Hats/Balls; remaining: Drink Cans/Snack Bags/Cushions.
-23Sprites directly reuse finished later-level original resource IDs. One transparent yellow quatrefoil cushion variant at Assets/Sprites/Level01/CourtyardItems/CourtyardCushion.png was generated with built-in image_gen from existing 200-7 shape reference. Original 200-7 was preserved.
- Project Editor builder Assets/Scripts/Game/Editor/Levels/LevelOneCourtyardBuilder.cs regenerates authenticated Level01.bytes and updates only native scene bindings. It refuses Play Mode and dirty scenes before writes. Original source art and old study/items remain for recovery; old Level01 scene/config backups are outside Assets at /private/tmp/courtyard-level01/backup.
- Existing FirstLevelTests updated to courtyard content; initial RED rejected old study title. New actual-pointer integration found left-cropped cushion, then verified24pickups, inactive-category stash, automatic refill/return, victory/Continue→Level02, energy charge once, replay restoring24.
- Native12model matrix covers iPhone12,12mini,12Pro,12ProMax,13,13mini,13Pro,13ProMax,14,14Plus,14Pro,14ProMax. All24shape bounds inside viewport and below order counts/above tray, backdrop/board projection agreement, toolbar physical floor coverage and shared white-rim/button center checks passed. Table can/snack were adjusted for mini/14Pro upper-HUD clearance. Captures are native Simulator target images, Metal row orientation normalized, not physical-device certification.
-574protected source PNG/Level02–07 scene/config hashes match. Level01.meta unchanged. Scene save also materializes current component default resource keys; no UI hierarchy or authored art fitting changed.
- Read-only review identified dirty-scene safety and test-resolution cleanup; both addressed and re-reviewed with no remaining important findings. Native dirty-scene rejection leaves the authenticated level bytes unchanged.

Full shared PlayMode initially passed91/91. A later run from free-aspect GameView1428×1546 produced one unrelated pan test failure (room already fits horizontally, panLimit0). No assertion or gameplay logic was weakened; final suite uses the application's portrait720×1560baseline, with temporary resolution/background state restored afterward. Final results are in the JSON reports.

Temporary MCP/UI timeout interrupted initial native screenshot attempt; the original Editor remained alive, connection recovered without forced termination, and native12profile validation subsequently completed.

Only first-level content/authoring and its tests/spec changed. No new runtime components, resource keys, per-frame allocation or framework code. Runtime renders24rather than25items; it adds one cushion texture and replaces the background. Physical-device touch/memory testing is not claimed.

Final verification:91/91PlayMode and96/96EditMode passed on final content. All12native Simulator profiles passed all24item bounds, UI separation, backdrop projection and footer checks.574protected files and Level01.meta unchanged. Actual screenshot: [iPhone13ProMax](final-preview.png); [iPhone14Pro](final-14pro-preview.png). [Generated-asset provenance and prompt](generation-record.md). Existing scene UI/resource lifecycle is retained; only authored Level01 content is replaced.
