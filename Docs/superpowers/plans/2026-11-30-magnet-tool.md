# Magnet Tool Implementation Plan

> Execute using independent rule/transaction and presentation tasks, then review and verify integration.

**Goal:** Fill one random active basket with actual matching items through a red-blue magnet sequence.
**Architecture:** An immutable plan reserves a basket. LevelSystem owns Begin/Complete/Cancel; no item mutation until commit. FirstLevelView owns noninteractive Effects and actual button.
**Spec:** Docs/Features/magnet-tool.md

## Tasks
- [x] Add MagnetCollectionPlan, MagnetActive and three Commands. Begin selects uniformly from eligible active orders, stash first, matches instance category, blocks picks/clock. Commit validates identity and all items, removes/credits once and invokes existing refill/victory. Cancel and round reset retire plan. Add focused EditMode tests.
- [x] Generate three transparent sprites individually with image_gen. Save PNGs under Assets/Sprites/UI/Magnet, native-import Sprite settings and author Resources/Prefabs/UI/Effects/Magnet via Editor APIs.
- [x] Bind HUD fourth button and implement charge, fly, staggered ghost/trail attraction, progress, completion, basket transition and cleanup. Use actual board transforms, clamp offscreen origins, pause in modals/background; preserve freeze time. Disable and restart cancel before normal cleanup.
- [x] Extend actual HUD tests and add focused magnet runtime test. Verify pause, commit-once, cancellations, missing resources and replay. Inspect two viewport captures. Run relevant EditMode/PlayMode, validator and review.

## Review focus
- Cancellation restores every source before commit; stale plan is rejected after restart.
- Same-category orders stay distinct and no object is synthesized or duplicated.
- Offscreen/mirrored/nonuniform instances retain recognizable ghost geometry.
- Clock and existing freeze hold both pause; background/modal resume never advances hidden sequence.
- Final-order victory and chained stash refill run through existing settlement.
