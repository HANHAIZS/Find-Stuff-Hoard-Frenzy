# MainMenu background seam

Native reproduction: Background parent bottom offset144 versus normal navigation height128 exposes16 canvas units. The camera color visible in this band matches the user screenshot. Changed background host offsetMin.y to126, leaving2units overlap beneath the navigation. Existing EnvelopeParent fitting and top anchoring are preserved. Both native authoring and fresh MainMenuBuilder use the configured bar height minus2.

26/26 existing menu PlayMode checks passed after explicitly focusing normal GameView for the pointer run. An earlier run with stale Simulator display routing failed pointer/HUD geometry checks; focusing normal GameView and repeating the same unmodified tests resolved those failures. No runtime logic or test expectations changed for this fix. Convention validation passed with zero warnings; Unity console had no errors.

All twelve iPhone12/13/14 Simulator profiles verified background host/image coverage at the top rim, positive background overlap, and floor-colored pixels at x10%/90%, eight canvas units above the normal bar. Existing128/168heights,21HOMEgap, safe hit bounds, callbacks and bottom paint also passed. Captures are native Simulator target images with Metal rows normalized. Simulation does not certify physical devices.

Returned Editor to MainMenu / iPhone13ProMax / Play / FileSaveStore. No added runtime allocation, components, dependency lookups or packages.
