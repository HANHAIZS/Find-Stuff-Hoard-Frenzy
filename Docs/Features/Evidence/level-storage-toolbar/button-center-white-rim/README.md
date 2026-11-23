# White rim through button centers

2026-11-22 user reference requires white top rim crossing the middle of all five circular buttons. Runtime now derives blue top and white Edge position from the same rowY as all five controls. Original tool order,120/108sizes, safe padding2 and tray gap16 are preserved. Single project source changed: PortraitScale.BottomHud.cs. Previous independent blue-surface offset is superseded.

4/4 existing bottom-HUD PlayMode tests passed, covering seven scenes, inset reflow/idempotence, settings rail, input bounds and physical-bottom pixels. Convention validation passed with0warnings, Unity console contained0errors.

Twelve native iPhone12/13/14 Simulator profiles passed exact white-edge/button-center equality within0.1canvas unit, toolbar height=inset+62, safe button bounds, tray separation, background UV agreement and bottom blue pixel checks. Each profile has full native screenshot; iPhone13ProMax reviewed visually. The unchanged original Edge PNG white band spans rows6–17 of27, including its center; the14-unit native image centered on rowY therefore crosses the button center as requested. No original Sprite bytes modified. These are simulator checks, not physical-device certification.

Restored Level02/iPhone13ProMax/Play/FileSaveStore. No new dependencies, per-frame allocations, scene/prefab edits or Inspector tasks.
