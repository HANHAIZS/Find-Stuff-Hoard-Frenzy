# Viewport and courtyard verification — 2026-11-24

Final range: **1.0x–2.0x**, default1x. The user's latest lower limit supersedes the original0.6x proposal. Removed all below-default background/matte handling before final verification.

- EditMode:23/23, job `ce4dfe1ac2ae4efe9548515f69472cfb` (contact arbitration, responsive math, first-level rules).
- PlayMode:15/15, job `2a33547ae2094a1e843e13ce35386d0d` (8 viewport cases,2 board-lift cases across all levels/two aspect ratios,2 extension-lifecycle cases,2 live HUD/input reflow cases,1 basket/stash audio case).
- Courtyard end-to-end:1/1, job `c88285ba99354acda421a7010c0249ce` (24 pickups, temporary storage/return, win, Continue to level2, restart).
- Minimum-limit regression was observed failing first for both wheel and pinch at0.6x, then passed after clamping to1x.
- Native codec comparison: exactly3 positions differ, all other definition fields equal. Retained1167 art/resource/other-level hashes match baseline.
- Convention validation passes with the pre-existing `MenuNavigationSystem.Request` ownership advisory. Final Unity console has no new compiler/gameplay errors; one MCP transport reconnect warning was observed.
- Independent read-only review: no unresolved important findings; resolved input-gate, HUD jitter, modal cancellation and held-contact lifecycle cases are covered by regression tests.

`verification.json` records job IDs, the earlier failed development run and its clean retry, review resolutions and limits. Full level plaintext and encoding keys are excluded.

## Native rendered inspection

![Selected table and bench items](courtyard-placements.png)

The can and white cup now stand on the tabletop; the straw hat is inward on the bench. The crop is from the final1x minimum capture. Other21 positions are unchanged.

![Level2 after returning to minimum zoom](level02-minimum-preview.png)
![Level7 zoomed with fixed HUD](level07-zoom-preview.png)

Preview images are resized from1170×2532 Unity GameView captures. Level2 is panned to the existing right boundary before returning to1x. The initial gameplay notice may still be visible in the zoom capture.

## Scope and remaining device work

Tests inject contact frames into the production raw-touch adapter and exercise actual EventSystem routing/drag arbitration. This is Unity Editor verification, **not physical-phone touch verification**. No new12-device simulator matrix is claimed. Existing levels2–7 single pan is retained; no first-level single pan is added. HUD/Popups/Effects keep existing hosts and transforms.
