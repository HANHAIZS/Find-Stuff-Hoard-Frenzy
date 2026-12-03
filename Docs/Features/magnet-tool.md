---
id: magnet-tool
title: Magnet fills one random active basket
status: Verified
owner: Project
created: 2026-11-30
updated: 2026-11-30
---
# Magnet fills one random active basket

## Goal
The approved red-blue magnet flies from toolbar slot4 to a random active basket and attracts its missing real items, completing that order.

## User-visible behavior
Enable the existing fourth toolbar slot using Tool3 magnet Sprite. Choose uniformly among active incomplete orders with enough matching remaining board and stash instances to fill the remainder. Take stash items first and then board items, including covered and offscreen instances. Duplicate-category baskets remain distinct. The magnet flies to the screen center (.35s), charges there with a gentle sway until .70s, highlights the selected basket until .95s, then shrinks and flies to its mouth by 1.25s. Only then do the reserved real items lift and fly in sequence (.65s per item with bounded stagger). A .30s finish pulse precedes existing basket departure/replacement. Preserve the original magnet orientation: only a gentle charging sway, returning to zero at docking; do not flip its head and tail. The magnet and its halo share one center; the docking position and landing point stay on the selected basket horizontal centerline with no lateral offset. Vertical docking is constrained to keep the effect visible. Maintain actual instance transforms for ghosts and screen-edge entry for offscreen items. Show progress per landing. Scene interaction and countdown/freeze duration pause during the effect. Settings/developer/background suspend the presentation. Tool cannot repeat during its effect.

## Out of scope
Inventory, spending, cooldown, billing, startup fixes, build/export, Blender and unrelated UI changes.

## Ownership and architecture
Begin/Complete/CancelMagnetCollectionCommands mutate via LevelSystem. LevelModel holds MagnetActive transient state, a project model MagnetCollectionPlan records immutable selection. FirstLevelView owns button, FX presentation and lifecycle. Commit only after all particles land; cancellation before commit restores real visuals with no item/order mutation. Validate plan identity, order identity and instance availability at commit. Existing Refill, stash-transfer and victory rules run once after commit. No Foundation changes.

## State and persistence
No save schema change. One active plan per round. A failed begin is a no-op with a short notice. Stale completion cannot mutate a new round. Commit-before-reset or navigation cannot grant twice.

## UI, prefab, scene, and Inspector impact
Runtime HUD slot4 enabled, original Magnet art reused. First-use Resources art template `Prefabs/UI/Effects/Magnet` at `Assets/Resources/Prefabs/UI/Effects/Magnet.prefab`, directly references generated Glow, Trail and Sparkle Sprites at `Assets/Sprites/UI/Magnet/`. Existing Effects host owns noninteractive ghosts and particles, existing Hint handles unavailable message. No Canvas or modal is added. Preserve all authored scene/prefab bindings and layout. Editor API authors/imports assets. Owner releases presentation instances on destruction, reuses template during scene lifetime.

## Integrations and failure behavior
No SDK. Missing effects leave gameplay unchanged and show a notice. Cancel on disable/restart/navigation. Settings and background pause sequence. Existing freeze hold pauses while magnet is active. Commit failure restores source sprites from model. Sounds reuse existing collection/completion cues, controlled by game sound setting.

## Performance considerations
One first-use resource load, bounded selected item ghosts/trails and small sparkle pool per activation. Cache all dependencies, no per-frame scene searches, resource loads or model lookups. Frame sampling uses cached RectTransforms.

## Acceptance criteria
- [x] Random eligible basket fills exactly its missing count with real items and distinct duplicate orders.
- [x] Stash priority, covered/offscreen items and no candidate handled.
- [x] Concurrent clicks, stale plan, cancellation/restart and no double credit covered.
- [x] Actual fourth HUD button, purple freeze coexistence, visual landing and basket completion validated.
- [x] Generated art alpha, noninteractive Effects, lifecycle and project conventions checked.

## Verification matrix
| Boundary | Check | Result |
| --- | --- | --- |
| Rules | EditMode transaction/selection/lifecycle regressions | 208/208 passed; includes 17 magnet rules cases |
| Runtime | PlayMode real pointer, staged counts, pause and cleanup | Magnet 6/6 passed; broader HUD/freeze/Spine regression 13/13 passed |
| Art | Imported alpha and runtime screenshot | Native alpha inspection passed; 720×1560 and 1080×1920 captures inspected |
| Project | Compilation and validator | Compilation succeeded; validator passed with one existing ownership warning |

## Definition of Done
- [x] Local rules and actual HUD flow pass with evidence.
- [x] Art and lifecycle inspected, performance/device limits stated.

## Implementation and verification — 2026-11-30

Core source changes: `Models/Levels/MagnetCollectionPlan.cs`, `Systems/Levels/LevelSystem.Magnet.cs`, three `Commands/Levels/*MagnetCollectionCommand.cs`, and `ViewControllers/Levels/FirstLevelView.Magnet.cs`. Existing HUD, clock, freeze, Settings, Spine and stash presentation owners are extended in their focused partials. `SpineOrderBasket.SetPaused` preserves its authored animation speed. `Editor/Menu/MagnetEffectBuilder.cs` authors the art template through Unity APIs. No scene or existing native asset is rewritten. No manual Inspector work remains.

Final EditMode job `3d48f177978f4eeeac62a23dcd72622e`: 208/208 passed (7.58s). Final magnet PlayMode job `e59e14cdd40c40a6b747bf8e2e7867f9`: 6/6 passed (35.33s). Earlier broader HUD/freeze/Spine run `7bf0e40b346740cfb23da3a169a6311a`: 13/13 passed. Tests use actual HUD pointers at levels1/2/10, reject repeated clicks, hold clocks, pause/resume in Settings, validate source restoration and replay, preserve existing freeze duration, reject missing art, and inspect both portrait viewports. A forced frame hitch verifies every landing is sampled before commit. Static basket fallback is awaited and pauses in Settings; disabling mid-transition restores its pose. Immutable plans cover duplicate-category baskets, stash priority, covered/offscreen sources, incomplete counts, stale identity, missing sources, chained stash refill and final victory.

Review findings addressed: clamp magnet within visible safe bounds; hide stale Hint at activation; sample the terminal landing frame even on a large time step; suspend nested basket/stash transitions and Spine animation with modal/background gates; reset static basket pose on interrupted cleanup. Pre-fix hitch regression failed before the fix. Foundation validator passes with the pre-existing `MenuNavigationSystem.Request` ownership advisory. Scoped source diff whitespace check passes. Unity compilation is successful. Test framework1.1.33 emitted an Editor-only `PlaymodeLauncher.BackgroundWatcher` null-reference on returning from PlayMode; all six tests completed successfully, and no gameplay exception was reported. This tooling exception was not changed as part of the feature.

Generated PNGs are original transparent outputs from built-in image_gen, imported as noninteractive Sprite art through Unity API. Glow max512, Trail/Sparkle max256, no mipmaps or compression. Sources: [Glow](../../Assets/Sprites/UI/Magnet/Glow.png), [Trail](../../Assets/Sprites/UI/Magnet/Trail.png), [Sparkle](../../Assets/Sprites/UI/Magnet/Sparkle.png). [Generation provenance](Evidence/magnet-tool/generated-assets.json), [verification record](Evidence/magnet-tool/verification.json), [attracting](Evidence/magnet-tool/attracting.png), [720×1560](Evidence/magnet-tool/magnet-720x1560.png), [1080×1920](Evidence/magnet-tool/magnet-1080x1920.png).

Allocations and drawable count are bounded by the selected missing item count plus ten sparkle Images and the magnet/halo; references and art are cached, and frame updates do not query architecture or load assets. This local verification does not establish physical iPhone frame time, memory or TestFlight behavior. No device build/export/upload was requested or performed.

## Center charging and centered docking revision — 2026-11-30

Status: Verified locally. Reused the existing transparent Glow, Trail and Sparkle art. The only runtime source changed in this revision is `ViewControllers/Levels/FirstLevelView.Magnet.cs`; no native asset, rule, inventory or save change. The existing FirstLevelView component owns all new timing and coordinate sampling; authored scene/prefab bindings remain unchanged and no Inspector step is required. Allocation count is unchanged, with cached images and points and no per-frame architecture/resource searches.

The magnet enters center in .35s, gently charges there until .70s, locks the selected basket through .95s, docks by1.25s, and then attracts the real instances in sequence. It stays upright at docking: no head-to-tail flip. Horizontal docking uses the basket center exactly; only vertical screen clearance may constrain the mouth position (50 units inside the existing35-unit viewport inset). The halo shares the magnet center. Item trails lengthen and contract during attraction. All terminal landing samples still precede the transaction commit.

New regression `ChargesAtCenterThenDocksOnEachBasketCenterlineBeforeAttracting` first failed against old behavior (job `c2e02d46f1034a4b846b514c8fd64e7a`, center distance438.63 vs expected<3) and now passes for all three basket slots. It checks charge size, delayed lock/attraction, zero lateral offset, shared halo center, upright docking and staggered starts. Existing attraction/cancellation screenshot sampling moved to the new timeline. The freeze coexistence regression explicitly exercises focus loss/return, because an earlier run lost OS focus and correctly held the freeze timer; product focus rules were not altered.

Final magnet PlayMode job `19d5526aecba48a98df555f1d124ca72`: **7/7 passed** (41.93s). Full EditMode job `b1d587ea8f5c4293b51c460a1f51a25a`: **245/245 passed** (4.72s). Foundation validator passed with the existing ownership advisory; scoped diff whitespace check passed. Unity compilation succeeded and the final console check returned zero errors. A scoped independent source/test review and final clearance/focus follow-up found no issues. Runtime captures cover720×1560 and1080×1920; charging, locking and upright docking were inspected.

[Verification record](Evidence/magnet-tool/center-charging/verification.json), [central charge](Evidence/magnet-tool/center-charging/charge-1080x1920.png), [target lock](Evidence/magnet-tool/center-charging/lock-1080x1920.png), [720×1560 docking](Evidence/magnet-tool/center-charging/magnet-720x1560.png), [1080×1920 docking](Evidence/magnet-tool/center-charging/magnet-1080x1920.png). Physical iPhone performance and TestFlight remain unverified; no build/export/upload was performed.
