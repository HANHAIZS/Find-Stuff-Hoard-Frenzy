# Lower blue bar with larger buttons

2026-11-22: User clarified lower blue background and slightly enlarged buttons. Final tool size120(previous112), icons scaled by120/112; settings108(previous101). The blue upper edge now follows row center−32(previous+24). With the same safe inset this lowers the top52canvas units. Eight-unit control safe-bottom margin, equal columns and16-unit tray clearance are retained.

8/8 existing BottomHudSafeAreaPlayModeTests and LevelCategoryFeedbackPlayModeTests passed. Includes seven-level geometry, settings rail safety/open-close, board input bounds, dynamic safe-area changes, bottom pixels, item pickup/category toast. Project convention validation passed with0warnings; Unity console had no errors.

Twelve iPhone12/13/14 Simulator profiles passed exact toolbar height=inset+36, tool120/settings108 dimensions, full control safe bounds, positive tray gap, native background/board UV agreement and physical bottom pixel coverage. Stash pickup helper invoked after each profile transition. Native Simulator captures normalized for Metal row orientation, not hardware certification.

Changed project presentation sources: PortraitScale.BottomHud.cs, FirstLevelView.StorageHud.cs and FirstLevelView.Settings.cs. Existing scene/prefab/art/package content, Resources keys, models and commands are unchanged. No added per-frame work, allocation or dependency lookup. The existing settings router lookup remains initialization-only. Restored Level02/iPhone13ProMax/Play/FileSaveStore.
