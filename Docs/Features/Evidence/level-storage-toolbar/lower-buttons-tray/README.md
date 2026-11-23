# Lower buttons and tray together

2026-11-22: row safe-bottom clearance8→2moves all five buttons and tray down6canvas units. Tray gap remains16; controls120/settings108 unchanged. Blue top follows its own preexisting boundary, independent of the row offset.

4/4 existing BottomHudSafeAreaPlayModeTests passed: seven levels, settings rail, board input, bottom paint and repeated inset reflow. Unity compilation had0errors; convention validator passed with0warnings.

Native iPhone13ProMax1284x2778 Level02: toolbar height98.76923 and y−793.3846 unchanged; tool row y−712.0001→−718.0001; tray y−572.4617→−578.4617. Native assertions passed; screenshot inspected. Returned Level02 Play Mode with FileSaveStore and native Simulator active. Prior twelve-profile checks apply to the preceding preset; this adjustment uses seven-level/dynamic-safe-area tests plus exact single-profile before/after readback. Physical-device testing is not claimed. No new runtime work or dependencies.
