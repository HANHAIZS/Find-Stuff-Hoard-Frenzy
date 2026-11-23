---
id: victory-coin-reward
title: Thirty-coin victory reward and wallet flight feedback
status: Verified
owner: Project
created: 2026-11-23
updated: 2026-11-24
---

# Victory coin reward

## Goal

User requests a top-left coin destination in the victory interface and coin collection effects on Continue. User explicitly selected30coins per won round and a30label at the coin pile's lower right.

## User-visible behavior

Show the existing coin icon/current balance at the victory popup's safe top-left. Display30at the pile's lower right. First valid Continue saves a30coin reward once, then shows a short stream of small coins from the pile to the wallet icon, with balance count-up and icon pulse, then uses existing next-level navigation. Duplicate clicks and reopening do not grant again. Insufficient energy/navigation failure retain the earned reward and existing popup behavior; retry only navigates. Cancellation never rolls back an already saved reward. Fixed reward is independent of star rating.

## Ownership and architecture

ClaimVictoryRewardCommand routes to cached LevelSystem/WalletSystem. LevelModel owns per-round claimed state and resets it on a new round. WalletSystem persists the candidate coin total before publishing it; failed saves keep balance/claim state unchanged and allow retry. Saturate at int.MaxValue. Guard reentrancy while balance observers run. Existing wallet schema and keys remain.

VictorySettlementPopupView owns cached wallet read/subscription plus noninteractive transient coin Images, balance animation and pulse. Original resources:Sprites/UI/MainMenu/Wallet/Coins.png and AmountPanel.png; existing MikadoBlack. Direct bindings authored with Editor APIs in the existing VictorySettlementPopup prefab and matching builder. No new Canvas, Resources key, production architecture or art. Continue/owner suspension owns the animation/callback gate; disable stops effects and releases the controller action guard.

## Out of scope

New shop products, new art/audio, star-dependent rewards, best-score persistence, extra currencies, save migration or Blender.

## Acceptance criteria

- [x] Left coin wallet and pile30label show correctly using existing art/Mikado, without intercepting taps.
- [x] Each won round receives exactly30once; save failure/retry, overflow and reentrant/double claims are safe.
- [x] Actual Continue shows moving coins/pulse/count-up before next navigation; energy retry cannot claim twice.
- [x] Owner hide/reopen/restart cleanup has no ghosts or permanent input gate; existing stars and next-level flows remain.

## Verification matrix

Focused EditMode claim/persistence tests; real pointer PlayMode effect/navigation/energy/cancellation plus existing victory and courtyard flows; native prefab readback/captures; compile and project validator; read-only review.

## Definition of Done

- [x] Scope, model ownership, UI lifecycle and failure paths verified.
- [x] Focused tests and conventions pass; evidence and changes committed.

## Verification evidence — 2026-11-24

- New claim tests RED5/5missing command, job1b44d10fc1834db79c8b2d7b2c1472a2 → GREEN5/5f899ca6f6f454a8885a8209adb823106. Full EditMode119/119passed, job4dc40f6c565148d8b99e5cbcc0af77ce.
- New real-pointer reward/effect/cancellation tests initially RED2/2, job2ec3d028d3a44695bcf9095eda96f409; complete victory suite13/13then passed, job8704075a11e3422eacb59b472a01b7f1.
- Screenshot inspection found authored30text clipped; visible-glyph regression failed characterCount−1(job2c73abc532c240af8daf3df4443e7f09). Native authoring corrected amount to76×56with overflow; final captures confirm visible30at pile lower-right and current balance at safe top-left. Source art and star geometry unchanged.
- Fresh-context review found fallback modal next-level path omitted claim. Both paths now share TryClaimVictoryReward; missing-presentation test clicks fallback Continue and checks+30. Re-review found no further blocker.
- Full PlayMode run771cdbec0d7c4ccaa845e5efb3057b8c:111/112passed; sole failure was an outgoing stash-view refresh against a replaced model board in ExistingNextLevelButtonAcceptsItsAuthoredScenePath. Guard refresh by identical definition reference; final affected23/23passed, jobcda5bce8bed5403a8f7e9fe70b724fc6 (71.77s), covering failed case plus victory, energy, complete courtyard and developer-win/Continue flows. The entire112suite was not repeated after that narrow guard.
- Project validator passed with its preexisting nested MenuNavigationSystem.Request warning; source diff check passed. Native prefab audit: only3existing documents changed (root/coin-pile child lists and view bindings),21newdocuments,0removed; original star transforms/PNG files unaffected. Builder and prefab match all six reward bindings, no root/child Canvas added.
- All reward/grant QA used MemorySaveStore; real-user save was not granted or reset. Existing WalletRepository/schema/key persist the credit. No Player build or hardware sweep performed. UI performance:10temporary noninteractive coins for approximately0.8s, one cached wallet subscription, no per-frame searches/QFramework lookup or resource loads.
- Known Unity Test Framework1.1.33BackgroundWatcher null exception on Play Mode exit (PlaymodeLauncher.cs113) is separate from project behavior; final focused run reported no project errors.
- Deferred minor robustness only: manually disabling just the popup while its owner stays enabled can retain the owner's reward-action guard. All supported hide/restart/navigation paths suspend through the owner and are covered. No ordinary UI path performs popup-only hide.

See [final screenshot](../Evidence/victory-coin-reward/settlement.png).
