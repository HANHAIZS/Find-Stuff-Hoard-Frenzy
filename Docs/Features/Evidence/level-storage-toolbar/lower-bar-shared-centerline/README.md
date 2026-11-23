# Shorter bar, same shared white-rim/button center line

2026-11-22: user requires shorter blue surface on iPhone12/13/14 while the white rim continues across all five button centers. Lowered the common row24canvas units; tray follows. Sizes120/108 and tray separation16 unchanged. Physical-floor clamp preserves2units below circular art on devices without bottom inset. Decorative portions may enter the home-indicator inset; centers and the majority of hit regions stay above it. This explicitly supersedes earlier full-rectangle safe-area expectations. Expanded settings rail retains its independent safe clearance.

4/4 existing BottomHudSafeAreaPlayModeTests passed, covering seven levels, no physical clipping, safe button centers/majority hit areas, dynamic inset reflow, actual center clicks for all five controls, expanded settings rail, input bounds and bottom pixels. Convention validation passed with0warnings and Unity console had0errors. No new test case; existing behavior expectations updated for the requested lower placement.

Twelve iPhone12/13/14 native Simulator profiles passed common white-edge/button-center equality within0.1unit, exact shorter height=inset+38, physical-floor coverage, usable button-center/majority-hit regions, tray clearance and background UV alignment. Native iPhone13ProMax screenshot visually inspected: blue body is shorter and the rim crosses the centers. Original PNGs and scene/prefab serialization unchanged. Simulator evidence does not certify physical devices.

Changed runtime presentation: PortraitScale.BottomHud.cs (row/floor clamp) and PortraitScale.cs (safe settings rail). No new lookups, components, per-frame allocation, resource keys, save/model or Foundation changes. Returned Level02/iPhone13ProMax/Play/FileSaveStore.
