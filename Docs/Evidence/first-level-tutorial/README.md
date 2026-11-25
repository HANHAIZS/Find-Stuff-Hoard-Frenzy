# First-level four-ball guide

Each entry/restart of level1 runs the guide, starting from the teal hollow ball236-6and continuing through the other3Balls. A circular current-item cutout and rounded basket cutout reveal original gameplay beneath a66%black mask. The generated glossy white arrow bobs vertically ±7UIunits every1.8unscaled seconds. Other items/HUD/gestures are blocked until all4arrivals finish; existing collection commands, animations, countdown and rewards remain authoritative. Popups/loading/pause/owner disable suspend or cancel presentation. Missing targets release the gate. Other levels have no guide.

Final30/30PlayMode tests passed (job ebcf3b9afe104829979a2bf3ad27b41b), including5new tutorial tests and existing courtyard, gesture, category/idle hint and audio regressions. Tests use real EventSystem clicks and native screenshot readback for3portrait dimensions. Both highlighted targets match the undimmed baseline; background pixels show the expected linear-space darkening. Screenshots wait for the original Spine basket entrance. See verification.json for exact IDs, tests and diagnostic history.

Only existing Guides input acceptance changes; no new Canvas or popup, scene/prefab YAML changes or gameplay/save fields. One view-owned Resources Sprite is cached once. Mask uses cached100row breakpoints, and rebuilds its small mesh only when target bounds change. Arrow motion and source bounds reuse cached objects; no per-frame resource/dependency lookup. Read-only review approved the integration and final rounded-mask code. Project convention validation passes with the existing Request advisory. Known Test Framework1.1.33BackgroundWatcher teardown exception remains separate from gameplay assertions.

Physical-device playback/input and a full Device Simulator notch/safe-area preset sweep remain unverified. These are native Editor captures at the named pixel sizes.

- [1170×2532](guide-1170x2532.png)
- [1284×2778](guide-1284x2778.png)
- [1179×2556](guide-1179x2556.png)

The original generated PNG is at Assets/Resources/Sprites/UI/Tutorial/DownArrow.png. Built-in imagegen was used, with the user’s clock/broom only as style references. Full prompt, reference paths and source hash are recorded in arrow-generation.json.
