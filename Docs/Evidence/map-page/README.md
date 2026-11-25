# Map page verification — 2026-11-25

Replaced the visible Levels page with Map, using six20-level themed cards. The user explicitly excludes only the malformed park export. Source order after House and Yard is Garage, Kitchen, Living Room, Beach, Patio. Internal enum value4and LevelsContent/LevelsTab names preserve routing/reference compatibility; visible captions are Map.

## Evidence

- Final focused PlayMode job `4ededc6c93414d99a3bce46ad2cf04b8`:11/11passed,19.72seconds. Covers count boundaries0/7/19/20/21/40/120, first artwork replacement, unlocked/locked style, actual raycast→ScrollRect drag, preserved scroll inside a group, group-boundary refocus, loading gate, tab reopen/reuse, two portrait layouts, HOME actual victory/start, energy popup and existing bottom navigation.
- Missing feature was observed first:2RED tests, job35be10f3a59e4be0bd87b8c030e8babe.
- Native progress Text mesh assertion verifies rendered MikadoBlack digits, not just text values. Initial clipped-count screenshot prompted Overflow/64height correction in prefab and builder.
- Prefab validator:valid,0issues. Exact readback:6maps,0selection Buttons, Map title.
- Read-only serialized-object audit:only4retained objects changed (2captions, page children, view bindings);70objects from7old level entry subtrees removed,238map objects added. All other retained native object blocks match byte-for-byte. No scene edits.
- Source hashes:all9supplied PNGs and5Lanhu exports match original bytes. No park asset is in Assets. See source-audit.json.
- Read-only code review approved; initially suggested pointer/focus assertions were added and passed.
- Conventions pass with existing Request ownership advisory. No compiler/gameplay errors in successful run. Known Test Framework1.1.33 teardown exception at PlaymodeLauncher.cs:113was observed after completion and is recorded separately.

## Visuals

![17of20, tall portrait](map-720x1560.png)
![17of20, shorter portrait](map-1080x1920.png)
![First map completed, clean artwork](map-completed.png)

Progress screenshots use isolated memory fixtures; user saves were not changed. Two aspect ratios are Editor captures; no new full iPhone simulator/device matrix is claimed. Future gray artwork remains original because no completed/color variants were supplied. Original art/captions/layout outside the approved Map boundary remain intact.
