---
id: idle-collection-hint
title: Fifteen-second idle hint for collectable items
status: Verified
owner: Project
created: 2026-11-24
updated: 2026-11-24
---

# Idle collection hint

## Goal

After15active gameplay seconds without an item click, gently highlight one visible, uncovered item matching an active basket. Help the player find a valid direct collection without moving the board or changing gameplay.

## User-visible behavior

A pale-gold breathing halo surrounds one eligible item until another item click. Correct, stash and blocked-item clicks clear the hint and restart the delay; empty-space/UI clicks do not count as item clicks. Pause counting and hide feedback during modals, loading, collection animation, dragging, background/pause or nonplaying states. Resume active timing after the interruption, excluding its first-frame delta; new round/owner disable resets. If no visible direct-match item exists, show nothing and retry at most once per second; do not point to a blocked/wrong-category item or pan the camera automatically.

## Ownership and architecture

LevelSystem exposes a read-only geometry/order query over viewport-accessible board points, reusing Hit/IsCovered and current orders. No model mutation or new save state. FirstLevelView caches that System once, owns unscaled active-idle timing, point sampling and one reused halo renderer; click/reset/disable hooks clear presentation. A small MaskableGraphic draws soft golden rings, rejects raycasts, has no Canvas/material/resource dependencies and never changes the source item transform or collider geometry. Existing board hierarchy depth is preserved.

## Out of scope

New art, item automation, camera auto-pan, hardware vibration, paid hints, timers/rewards/economy changes, standalone managers or Foundation edits.

## Acceptance criteria

- [x] No hint before15active seconds; one visible direct-match uncovered item pulses afterward.
- [x] Real item clicks reset it; selected item's original transform and model state remain unchanged by highlighting.
- [x] Modals/background/busy/drag/win do not consume idle time or show hint; replay/disable clear it.
- [x] No eligible item yields no false hint; components reuse and remain noninteractive.

## Verification matrix

Read-only candidate tests for categories/occlusion/no mutation; accelerated clock fixture plus real pointer PlayMode visibility/reset/pause/reuse and screenshot; existing pickup/lifecycle flows; compile and project validator.

## Definition of Done

- [x] Focused domain/UI checks pass with recorded results and native visual inspection.
- [x] Source ownership/performance reviewed, conventions pass and changes committed.

## Verified evidence

- Initial candidate tests RED2/2missing query, job449a0f4d7d8d42138ff08030fba3adb1; initial UI tests RED2/2missing idle clock, job1a6173131778480fb1fb0fdbc41e6a49.
- Full EditMode121/121passed, job3272b01cd2f746569d51356ba177c3a4. Covers direct-match-only selection, independent blocker removal and no model collection/state changes.
- Focused PlayMode9/9passed, job4465bcfe4828441fbf54b422d44fbb4c (43.94s). New tests accelerate only the private presentation elapsed field around15seconds, check no early halo, visible eligible target, unchanged source positions/scales/model count, actual pointer reset, one-object reuse, owner disable reset, modal/pause exclusion and win suppression. Existing blocked shake, real stash/category landing, complete courtyard/next/replay, stash flights and developer-win/Continue remain green.
- Native1080×1920capture reviewed:gold halo around the visible collectable teal ball; no source transform changes. Accelerated fixture leaves the initial tutorial toast visible; at a real15seconds that2.7-secondtoast has already expired. Screenshot:Docs/Evidence/idle-collection-hint/hint.png.
- System/Controller dependencies are cached only at initialization. View reuses a point list and one384vertex halo; candidate scan occurs only after delay or at most once/second when none exists. No per-frame dependency lookup, resource load or scene search. No authored assets/prefabs/scenes changed. Query's local visited-item set is allocated only per candidate search.
- Project convention validator passed with its existing nested Request heuristic warning; compile check0errors and source diff check passed. Known Unity Test Framework1.1.33BackgroundWatcher exception on Play Mode exit is unrelated to project code. No Player rebuild, hardware sweep or actual-user save mutation.
