---
id: victory-coin-reward
title: Thirty-coin victory reward and wallet flight feedback
status: Verified
owner: Project
created: 2026-11-23
updated: 2026-11-26
---

# Victory coin reward

## Goal

User requests a top-left coin destination in the victory interface and coin collection effects on Continue. User explicitly selected30coins per won round and a30label at the coin pile's lower right.

## User-visible behavior

Show the existing coin icon/current balance at the victory popup's safe top-left. Display30at the pile's lower right. First valid Continue saves a30coin reward once, then shows six readable coins that pop into a compact cluster, briefly settle and flip while accelerating sequentially to the wallet, with arrival sparkles, stepped balance count-up and icon pulse, then uses existing next-level navigation. Duplicate clicks and reopening do not grant again. Insufficient energy/navigation failure retain the earned reward and existing popup behavior; retry only navigates. Cancellation never rolls back an already saved reward. Fixed reward is independent of star rating.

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

## Reference flight refinement (2026-11-24)

User supplied /Users/zhangshuai/Movies/箭头37关超完整演示.mov, specifically3:07–3:09. Frame inspection shows a compact larger-coin group near the reward origin, a short pop/spread/settle, sequential accelerating upward collection with coin flips, then repeated bright sparkles at the HUD and stepped balance increase. Reproduce that movement in the existing victory screen rather than copying the reference game's immediate HOME navigation. Keep30coins/once, persistence, wallet target and current continue/energy behavior. Use six readable coins, a0.16sburst+0.12ssettle,0.075slaunchoffsets,0.45saccelerating flights and a short sparkle tail (approximately1.35soverall). No new art, Canvas or economy behavior. Tests should await actual completion/energy popup rather than rely on the old fixed0.8seffect.


### Refinement verification

- Movement regression first failed against the original immediate-flight effect: coins had moved 510.5 design units during the expected pop phase (job b5a2866d3f3241b6856b65fb2ce98f39). It now verifies compact spread, turning profiles, arrival glints, final balance and transient cleanup.
- Final focused PlayMode: 18/18 passed (job d61629942b714c8eb0e351f4fbcf81f3), including reward/duplicate claims, interrupted collection, energy shortage/retry, next-level/final-level navigation, stars and popup layouts. The first run exposed a test clicking the shortage close button during its opening motion; the test now awaits UiPopupMotion completion before the real pointer click.
- Reward EditMode: 5/5 passed (job 409d1e1563a54a209364f93c1f954efd), covering once-only credit, save failure/retry, stars/new round, overflow and observer reentrancy.
- Visually inspected pop, flight and arrival Game View captures at 1080×1920. Arrival glints render over the wallet through the existing noninteractive effects root, which moves to the last sibling during collection; there are no Canvas or prefab changes. See [pop](../Evidence/victory-coin-refinement/pop.png) and [arrival](../Evidence/victory-coin-refinement/arrival.png).
- Original pile/30 caption fades into the flying coins and stays consumed on retry or interrupted collection; a new round restores its visibility. Six temporary Images plus one procedural seven-glint Graphic are destroyed on completion/disable. Duration is approximately 1.365 seconds, using unscaled time. No per-frame resource loads, hierarchy searches or QFramework dependency resolution. Economy and navigation production code are unchanged.
- Unity compiled with no new console errors; project validator passed with its existing MenuNavigationSystem.Request ownership warning. QA used isolated MemorySaveStore; no actual-user wallet changes. No hardware or Player-build verification performed.


### Larger flying coins (2026-11-24)

User found the collection coins too small. Increase their authored dimensions by 50%, from 36/39/42 to 54/58.5/63 design units, keeping the existing six-coin spread, flip, timing, arrival effect and reward logic. Verify the existing real-pointer collection, reference movement and interrupted collection tests, plus rendered pop/arrival captures.

Verification: focused PlayMode 3/3 passed (job 3c762da6e25a48a3b5d1b11f0117b82f), including collection/navigation, compact pop/flip/sparkles and interrupted/reopened reward safety. Inspected updated 1080×1920 pop and arrival captures. Unity reported no compile errors; foundation validator passed with its preexisting Request ownership warning. Only flying Image dimensions changed; no prefab or source art edits.


### Wallet icon overlap adjustment (2026-11-24)

The user requests that the victory top-left coin move slightly right and cover the amount panel's left edge. Move only Wallet HUD/Icon anchoredPosition.x from-78 to-54 (24design units total; the user requested a further10after viewing the initial14-unit adjustment); preserve its y/size/scale/pivot, amount panel, balance caption, wallet safe-area placement, sprite bindings and authored raycast/fitting. The icon already draws after the amount panel. Update the Editor authoring recipe to the same position. Reward flights and arrival sparkles already sample the live icon center; no runtime/economy changes are needed.

Verification: native prefab readback/serialized diff restricted to the Icon RectTransform, rendered wallet preview, existing real-pointer Continue/reward-flight test, compile and convention check. Backup outside Assets:/Users/zhangshuai/Documents/ChatGPT/Hunt/CoinWalletOverlap. Verified: native readback and exact prefab comparison show only Icon anchoredPosition.x changed; amount-panel/balance transforms and all other prefab data are identical. Inspected the 1080x1920 rendered wallet crop at Docs/Evidence/victory-wallet-overlap/wallet-preview.png. Focused PlayMode2/2passed (a55a733b47f84ba5848619b306fdf4c1), covering real-pointer Continue/reward/navigation and pop/flip/sparkle/arrival behavior. Project validation and diff check pass with the existing ownership advisory. Tests use MemorySaveStore; no real wallet changes or runtime/economy edits.


## Approved first-version coin collection audio (2026-11-26)

User selects the first preview: soft flying sound, successive incoming-coin chimes and final confirmation. Copy AudioPreviews/VictoryEffectsV1/victory-coins-flight-v1.wav byte-for-byte to Assets/Art/Audio/CoinReward.wav; do not import crisp v2 or star sounds. Bind coinReward in existing Resources Audio/GameAudio through native APIs, preload/decompress PCM. Reuse one additional GameAudioView 2D sound source, volume governed by existing Sound preferences, independently of Music.

VictorySettlementPopupView caches GameAudioView at coin-reward initialization and starts the clip only when a valid nonempty PlayCoinReward actually starts the six-coin animation. Existing claim command/duplicate guard remains authoritative; clicks after a consumed reward only navigate. Cancel an active flight on owner disable/teardown and stop this cue; natural completion leaves the last short audio decay free to finish, preserving existing 1.365s visual/navigation timing while the 1.48s file tail decays. Audio settings/pause stop short effects without resuming a stale cue. No layout, scene, prefab, reward amount or save-schema changes. No runtime dependency lookup or source creation per reward.

Verify real Continue trigger (not stars/win/show), selected source bytes, no restart from duplicate claim clicks, active-flight interruption stop, Sound mute/suppress/no late replay, unchanged wallet reward/coin flight and existing audio lifecycle regressions. No physical-device listening claim.


Audio binding detail: popup initialization caches GameAudioView.Current, an existing-instance accessor with no initialization/lookup. It deliberately does not call Ensure, so entering victory cannot reselect the ordinary background loop after PlayVictory silenced it.


Verified 2026-11-26: **13/13** selected PlayMode cases passed, job `857177d8bdb74c0183cff741ec06d16f`. Two new tests first failed for the absent Coin Reward source (`1a2093752ef34ee383c83de299a46554`). Actual Continue now plays the first approved 1.48s clip with coin animation; win/reveal do not. Duplicate clicks do not restart it; owner interruption stops it; muted starts and unmute do not replay stale sound; Sound-off stops active playback; timeScale zero and Music independence pass. Existing30-coin persistence/claim-once, flight/cancellation/reopen, button/blocked/collection/music lifecycle tests pass. WAV bytes exactly match first preview; native preload/PCM binding authored, no v2/star sound imported. No scene/prefab/layout change; original1.365s visual/navigation rhythm retained with natural short audio tail. Cached Current avoids restarting legacy music at victory setup. Foundation/diff checks pass with existing ownership advisory; fast Play 1/1 retained. No physical-device listening or full-suite claim. [Evidence](../Evidence/game-audio/first-coin-reward-2026-11-26.json).
