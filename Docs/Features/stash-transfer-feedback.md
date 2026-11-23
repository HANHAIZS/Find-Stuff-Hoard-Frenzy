---
id: stash-transfer-feedback
title: Fast visible auto-collection from stash to baskets
status: Verified
owner: Project
created: 2026-11-23
updated: 2026-11-24
---

# Fast stash-to-basket feedback

## Goal

When a replacement/unlocked order collects matching stash items, show each original stash icon quickly flying into its actual destination basket with shrinking/light arc and landing feedback. Approximately0.14–0.22unscaled seconds per item, in matching order. Retain the established board→basket and board→stash cadence.

## User-visible behavior

Keep original stash icons until launch; fly matching items sequentially into their actual baskets, with visual counters/landing feedback before final state/result.

## Ownership and architecture

LevelSystem retains immediate deterministic matching, chain refills, counts, victory and progress. Emit an immutable per-item StashToOrderEvent carrying item, destination, actual order reference and arrival count. The view queues notifications, preserving rendered stash item/slot identity until launch. After the triggering board pickup arrives, display replacement order labels/counters, hide each originating icon, animate a noninteractive ghost in the existing Effects layer and play basket landing feedback. Update arrival counts in order; only after all queued transfers render authoritative final state and show result. Legacy extra-order unlocks use the same animation path.

## Out of scope

No new Canvas, prefab/art/Resources load, save schema, gameplay reservation or Foundation changes. No logical transfer is applied again by presentation. Remaining stash icons compact on final render. Busy input serialization covers the flights. Disable/replay/navigation invalidates queued visual work and removes ghosts, preserving committed gameplay state; subscriptions end with the scene owner.

## Acceptance criteria

- [x] Real-pointer refill consumes multiple waiting items visibly from their original slots into the correct basket, once each.
- [x] Arrival feedback and final labels/counts match the synchronous model, including chained order completion and victory after visual completion.
- [x] Disable/replay cancels ghosts/queue without duplication, stuck input or save changes.
- [x] Existing pickup/stash/full-tray/replay/next-level behavior passes; no new compile errors; project validator passes.

## Verification matrix

Real-pointer multiple-item return, cancellation/replay, full courtyard win/Continue, existing seven-level basket/stash tests; EditMode model refills/victory; compile and convention validator.

## Definition of Done

- [x] Accepted visual path and lifecycle cases pass without changing logical matching.
- [x] Focused runtime/model regressions and project validator pass; documentation/evidence saved.

## Verified evidence

- Initial two actual-pointer tests failed with no transfer ghosts, job2556cc7738534ad18ae86f82415560c0.
- Whole-GameObject disable initially left busy=true, reproduced by job0590633ceff04417ad0fa550930b65e5; fixed by owning/canceling the entire collection coroutine plus board/stash ghosts and check marks, then rendering committed state. Repeated/replay cancellation passes.
- Fresh-context review found legacy newly unlocked basket not revealed before first flight; dedicated visibility regression failed job2ae6dd6ee209432c9ccaea09cafecce1. Reveal receiving box/retire lock before first yield; re-review clean, no deferred findings.
- Full EditMode114/114passed, jobacd060444d914fd19888179714acd626; final focused PlayMode10/10passed, job01484d29240e403aa8bb5bbbaf3dda1c (55.68s). Includes two-item source-preserving flights, visible destination, disable/replay cleanup,24-item full courtyard solve/Continue, blocked shake, real stash landing/category lifetime/full-tray fallback, all seven basket previews/replay and developer forced-win/Continue.
- Original model matching/refill/progress remains synchronous and unchanged apart from notification. Intermediate transfer arrival counts/order references are captured before chained refills. Rendered source-slot map prevents stash compaction from changing ghost origins.
- Project convention validator passed with the existing nested Request ownership warning; compile check reported0errors. No scene/prefab/art/Inspector changes, new resources, Canvas or per-frame QFramework lookup. One transient noninteractive Image per active transfer and a bounded queue; no device sweep or Player build for this presentation-only change.

Changed production sources:LevelSystem.cs (committed notifications), Events/Levels/StashToOrderEvent.cs, FirstLevelView.StashTransfers.cs (scene-owned queue/flight/cleanup), and focused FirstLevelView hooks in core/Room/Spine/Settings. Resource ownership stays with the existing Effects/HUD domain.

2026-11-24regression correction: an outgoing view can retain its original definition while a test/command replaces the shared model with a different board. CancelCollectionFeedback now refreshes only if IsReady and the definition reference still matches, preventing stale array access during disable. Reproduced in the full coin-reward regression, then ExistingNextLevelButtonAcceptsItsAuthoredScenePath plus affected23tests passed (jobcda5bce8bed5403a8f7e9fe70b724fc6). Normal same-board cancellation still renders committed state.
