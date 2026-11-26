---
id: victory-settlement
title: Two-stage victory celebration and timed star settlement
status: Verified
owner: Project
created: 2026-11-22
updated: 2026-11-25
---

# Two-stage victory celebration and timed star settlement

## Goal

Replace the existing generic victory result with the user's two reference screens: logo plus supplied confetti, then an interactive timed-star settlement and Continue navigation. The user approved this design with “实行”; implementation is in progress.

## User-visible behavior

- Winning freezes the round's gameplay elapsed time and displays FIND STUFF matching reference one, with the supplied dual-emitter confetti starting simultaneously.
- Logo entrance: 85% → 115% → 95% → 100%, about 0.65 seconds, using unscaled presentation time. A tap anywhere advances to settlement exactly once, including during the entrance; that tap cannot also press Continue.
- Settlement matches reference two, has an entrance pop, shows a dynamic m:ss time, three independently controlled stars and the Continue button.
- Confirmed by user: time ≤300 seconds earns3 stars; >300 and ≤900 seconds earns2; >900 seconds earns1. The 10–15 minute interval explicitly remains2 stars.
- Confirmed timing semantics: actual active gameplay only; setting/quit modals, storage-full failure waiting and application pause or focus-loss time are excluded. A paid storage revival retains accumulated time; replay starts a fresh timer. Victory and celebration do not keep increasing it.
- Continue uses the existing next-level/energy navigation. Repeated clicks cannot trigger multiple loads or spend energy twice. Insufficient energy retains settlement and uses the existing energy-shortage popup. With no installed next level, Continue returns to Home instead of loading an absent scene.
- Continue awards30coins once per won round, with a30pile label, top-left balance/icon and coin-flight/count-up feedback before navigation. See [victory-coin-reward.md](victory-coin-reward.md).

## Out of scope

New levels, leaderboards, best-score/star persistence, store pricing, failure-popup redesign, unrelated audio redesign and Blender.

## Ownership and architecture

LevelModel owns current-round timing and immutable win result. LevelSystem computes active timing/star rules through project Commands; state mutation stays outside view callbacks. Existing QFramework Architecture remains the only owner. A focused FirstLevelView victory partial owns lazy popup/effect creation, same-instance reuse, transitions, next navigation and teardown. Dedicated presentation controllers manage layout and animation, with cached model/system dependencies. No Foundation package edits.

## State and persistence

No save schema changes. Existing victory/progression persistence remains exactly once in LevelSystem. Settlement stars/time are per-round presentation state. Timer lifecycle resets on StartLevelCommand and freezes on Won, continuing from prior active time after successful storage revival.

## UI, prefab, scene, and Inspector impact

- First-use resource: Assets/Resources/Prefabs/UI/Popups/VictorySettlementPopup.prefab, key Prefabs/UI/Popups/VictorySettlementPopup; one cached instance per scene owner.
- Confetti resource: Assets/Resources/Prefabs/UI/Effects/VictoryConfetti.prefab, key Prefabs/UI/Effects/VictoryConfetti; texture under Assets/Sprites/UI/Victory, source documentation under Assets/Art/DesignImports/VictoryConfetti.
- Existing Popups hosts the input-blocking two-stage presentation. As with the previous Result Modal, FirstLevelView owns this terminal-result domain outside the Replace router: the existing routed energy popup can overlay settlement without retiring it. Existing Effects hosts confetti with raycasts/interactions disabled. No new Canvas or independent sorting authority.
- The source zip contains a prefab, texture and Arrowfall.VictoryConfettiEffect script:160 pooled UI pieces,4 bursts from both lower corners,5 colors. Preserve visual motion and reuse; adapt project ownership/namespace and unscaled timing if necessary. Do not follow bundled install instructions blindly or overwrite matching GUIDs without checking existing ownership.
- Existing logo and Continue art should be reused where visually matching. The victory cover itself has no exports; original matching slices are available on `切图2` (84974c68-8161-4137-9d0c-6f3128f3622b): base2217 and independent stars2220/2223/2226. Use those downloaded PNG bytes directly, no generated replacement. Preserve source references and authored aspect without claiming whole-image controls are independently editable.
- Production popup invariant: DimBackground/PopupContent (required0.97 translucent black dim; the level remains visible underneath, per the user’s latest direction), no root Canvas, first-use load/reuse/owner teardown, protected unrelated Inspector values. Existing scenes/prefabs and storage-full flow remain intact.

## Integrations and failure behavior

Offline victory presentation uses local assets; no Lanhu account request at runtime. Missing/bad presentation assets keep the existing generic victory fallback and never block level completion/navigation. Missing optional confetti does not suppress settlement. Scene loading gates both stages; teardown cancels animation and stops confetti. No grant or energy spend before the accepted Continue action. Accepted Continue saves the30coin claim once before the visual flight; retry after navigation/energy failure cannot claim again.

## Performance considerations

Reuse the supplied160 confetti pieces and cached popup; no per-frame resource loads, scene searches or QFramework dependency lookup. No eager startup load. Runtime timing uses a monotonic source and explicit active-state gates, not a save timestamp susceptible to wall-clock changes.

## Acceptance criteria

- [x] The concrete interaction/timing/animation design is reviewed before implementation, per the brainstorming workflow.
- [x] Tests pin300/900 second boundaries, pause/background exclusions, revival accumulation, replay reset and freeze at win.
- [x] Real pointer tests cover logo anywhere-tap → settlement without click-through, Continue next-level, duplicate prevention, insufficient energy and final-level Home.
- [x] Confetti is visible, pooled, non-interactive and cleaned up; stage animations use unscaled time and restore correct final scale.
- [x] Dynamic1/2/3 stars and actual time match the two reference screens at representative portrait resolutions.
- [x] Missing resources and owner disable/re-enable/destruction are handled; existing failure and menu behavior stays correct.

## Verification matrix

| Boundary | Required evidence | Result |
| --- | --- | --- |
| Source inspection | Zip contents/source and actual Lanhu metadata | Original Lanhu4 PNGs verified byte-for-byte; supplied confetti imported with preserved GUIDs |
| Timing/ratings | EditMode tests and monotonic clock fixtures | 84/84 EditMode passed; see Evidence/victory-settlement/editmode-84.json |
| Interaction/lifecycle | PlayMode real pointer and navigation checks | 73/73 full PlayMode passed; see Evidence/victory-settlement/playmode-73.json |
| Visual | Two portrait captures and source reference comparison | Eight fresh captures reviewed at720×1560 and1080×1920; mask retained |
| Project | Conventions, compile, relevant regression suites and review | Conventions0 warnings; popup0 issues; compile0 errors; fresh review findings fixed |

## Definition of Done

Accepted design implemented. Exact assets/resource owners are recorded;84 EditMode and73 PlayMode tests pass; representative screenshots were reviewed. Existing authored assets remain intact. Physical-device runs and GPU profiling were not performed. Final records: [Evidence](Evidence/victory-settlement/README.md).

## Implementation details

- Original Lanhu PNGs: `Assets/Sprites/UI/Victory/StarBase.png`, `StarLeft.png`, `StarCenter.png`, `StarRight.png`; all four match downloaded bytes, recorded in `Evidence/victory-settlement/original-slices.json`. Logo, green button, amount-panel timer, clock, coin pile and Mikado font reuse existing direct references. Unearned stars leave the original empty blue sockets visible. No AI-generated artwork is used.
- Popup authoring: `Assets/Scripts/Game/Editor/Levels/VictorySettlementPopupBuilder.cs`; runtime `VictorySettlementPopupView`, `VictoryRaysGraphic`, `FirstLevelView.Victory.cs`. Prefab authored and patched only through Editor APIs. Both ray graphics explicitly require CanvasRenderer. No existing scene or production prefab was edited.
- Timing: LevelSystem caches the Foundation monotonic clock and MenuModel. Two reusable scene-owned UpdateLevelClockCommand instances cache LevelSystem on first execution; the frame loop has no recurring dependency lookup or resource load. Independent focus/pause gates prevent interleaved resume callbacks from counting background time. Paid revival retains active elapsed time and excludes failed waiting.
- Confetti: user prefab imported through AssetDatabase.ImportPackage after GUID-collision audit, then moved with AssetDatabase.MoveAsset. Source controller keeps original160 pieces, palette and motion; namespace/base and time access adapt to ClutterHuntController/unscaled time. Confetti root CanvasGroup and every Image reject raycasts. Lifetime belongs to FirstLevelView; disable stops playback and hides presentation, re-enable retains settlement stage, destruction releases instances.
- Continue accepts an authored scene path through LevelCatalog.Number, falls back to Home only when there is no installed successor, preserves the existing energy popup and navigation failure handling, and uses a synchronous action guard plus the existing loading gate.

## Decision log

- 2026-11-22: User requests two-stage win UI and provided confetti zip and two images.
- 2026-11-22: User confirmed10–15 minutes earns2 stars; ≤5 minutes3, ≤15 minutes2, over15 minutes1.
- 2026-11-22: Read-only source checks confirm supplied confetti mechanics and Lanhu victory-page lack of individual exported slices. No game scripts, assets or scenes changed during this design inspection.

- 2026-11-22: Corrected the initial Lanhu inspection after the user pointed out the slice sheets. Original blue base and gold star fills were found on 切图2 and downloaded unchanged.
- 2026-11-22: User approved implementation. Initial timing tests9/9 failed as expected, then full EditMode passed84/84 including revival continuity. Initial UI tests4/4 failed before implementation; six focused presentation/navigation tests passed.
- 2026-11-22: Visual pixel regression reproduced scene showing behind the dim (0.176 corner value); opaque backing fixed the reference black background. Final review identified independent desktop focus gating and missing ray rendering; targeted regressions were observed failing before correction.

- 2026-11-22: Latest user correction: both victory stages must use a translucent mask, not a solid black background. Remove the temporary opaque backing; keep the project-profile0.97 black dim and verify the underlying game remains visible.

- 2026-11-22: Final mask version verified:84/84 EditMode,72/72 PlayMode,0 compilation errors,0 convention warnings,0 popup-validator issues. Final screenshots reviewed and source hashes archived under Evidence/victory-settlement.

- 2026-11-22: User reports star fills misaligned with their frames. Reopened for a focused transform correction; fit source gold alpha contours to each original blue socket without changing PNGs, mask, timing, ratings or navigation.

## Star socket alignment correction (2026-11-22)

The initial fills were positioned approximately and rendered about5–6% larger than the dark-blue interiors. The left fill covered14.16% beyond its socket in the independent source-contour regression. Original gold-alpha contours were registered against the three blue socket masks, yielding the following authored transforms in Settlement coordinates:

| Image | Size | Position |
| --- | --- | --- |
| StarLeft |106.00583 ×103.52409 |(-130.28618,136.86113) |
| StarCenter |126.30463 ×116.31443 |(-0.45314,165.08540) |
| StarRight |106.81200 ×105.03180 |(129.43145,136.10954) |

Changed only these RectTransforms in VictorySettlementPopup.prefab and corresponding builder arguments. The original four PNG hashes, Image preserveAspect, all other authored popup properties, mask and gameplay logic remain unchanged. A source-pixel contour test checks both overflow onto the white border and exposed-blue gaps (each below2.5% allowance for edge shading/antialiasing); it failed on the old geometry and passed with this correction. Nine focused victory tests passed, including refreshed720×1560/1080×1920 captures and1/2/3 star states. Final regression passed:73/73 PlayMode and84/84 EditMode, convention0 warnings, popup validator0 issues, console0 errors. [Alignment evidence](Evidence/victory-settlement/star-alignment/README.md).

## Sequential elastic stars (2026-11-23)

User requests earned stars to appear one at a time with elastic pop motion. Keep original star PNGs, socket transforms and rating/navigation rules. On first entering settlement, start earned fills at zero scale, then reveal left→center→right with0.22s stagger, each scaling0→1.20→0.90→1.04→1over0.48s after a short0.12s entrance lead-in. Use unscaled presentation time. Unearned sockets remain empty. Continue stays usable under its existing guard during the visual sequence. Disable/hide/reset cancels the sequence and restores authored scales; reopening an existing settlement shows its completed awarded stars. No additional Canvas, Resources loads, save state, art or Inspector changes.

- [x] Verify earned1/2/3star order, elastic overshoot/rebound and exact final scale with timeScale0.
- [x] Verify interrupted owner hide/reopen, existing victory interactions and socket alignment.

Verification: two focused regressions first failed on the old immediate scale1stars (PlayMode job7af7a096375b4f0c8b3d48e18e1df3a1); after implementation,12/12related PlayMode tests passed (job191a8a15adaa4099baaeb70b900ee984), including complete victory suite and developer forced-win/Continue integration. New tests cover1/2/3earned stars, stagger, overshoot/rebound, timeScale0, exact endpoints and mid-sequence owner disable/reopen. Unity console0errors; project validator passed with its preexisting nested Request ownership warning. Changed runtime file:VictorySettlementPopupView.cs; no prefab/scene/art changes or new resource loads. No device sweep or Player rebuild was needed for this local presentation change.

## Reference-driven star placement refinement (2026-11-23)

User supplied a closer reference where gold fills meet the white frame inner wall. The earlier dark-blue-only contour fit retained a visible dark inset. Fit original gold PNG silhouettes against the supplied reference after plate registration; enlarge fills approximately5–6%and refine each center. Preserve original art/aspect, base/timer/mask and elastic animation. Validate exposed navy below0.3%of socket area, with up to8source pixels for the original inner-wall shadow transition, while preserving the white outer frame. Changes are limited to three authored RectTransforms and matching builder values; no scene or runtime logic changes.

Verified: strengthened source-contour test observed old navy gap1.0554%and failed; corrected geometry and all11victory PlayMode tests passed, job260c9c11e3224758acccf192e3af228c. Fresh720×1560/1080×1920captures reviewed against the supplied reference. Only three position/size pairs in the prefab and builder changed; no runtime work, original-art or animation changes. [Reference refinement evidence](Evidence/victory-settlement/reference-refinement/README.md). Known test-runner exit exception is documented separately from project behavior in that record.


## Animated reward rays (2026-11-24)

Animate existing StarRays and CoinRays in VictoryRaysGraphic: unscaled slow angular flow (gold8degrees/sec, coin−13degrees/sec), subtle brightness breathing with distinct periods. Gold rays remain clipped to their authored upper semicircle; animate geometry, not star/coin/timer transforms. Preserve authored colors, sizes, sorting, raycast exclusion and original popup prefab/Resources key. No new art, Canvas, model mutation or asset loading. Only active visible ray components tick; disable stops updates and re-enable starts a fresh phase. Use existing popup visibility/owner lifecycle. Verify timeScale0, angular/alpha change, clipping, noninteractive behavior and reset, then existing victory/navigation/reward regression and native rendered captures.

- [x] Unscaled angular/brightness motion for both rays with upper-half boundary preserved.
- [x] Hide/reopen resets motion; no transform/color/input or asset changes.
- [x] Native rendering, focused victory tests, compile and convention validation.


Verified2026-11-25: existing14victory regression cases passed on unchanged production code; after fixing a test-only reflection overload, the new dynamic lifecycle/render test passed separately (job76f9941b9251406daf2b942818b90cb2). Screenshot reviewed, convention validation passes with the existing Request advisory, Console0errors, diff check passes. One broad retry was interrupted by assembly reload and is not counted as a full passing suite. Only VictoryRaysGraphic runtime and its focused test changed; no authored assets or Inspector work. [Dynamic-ray evidence](../Evidence/victory-dynamic-rays/README.md). Mobile GPU profiling remains unperformed.


## Supplied transparent celebration videos

Combine the two videos from the user-supplied 胜利动画.zip in the existing first victory stage. Start Logo and Characters together after both prepare. Preserve each source aspect ratio in the existing safe-area fitted celebration. Keep the finished Logo frame visible and let the Characters finish to transparency. Tap-anywhere immediately stops video preparation/playback and opens settlement with the existing same-frame Continue guard. Retain supplied confetti. Use existing victory music, with embedded video audio muted. Missing/failed/late video preparation restores the existing logo presentation and leaves settlement accessible.

Video alpha data was independently decoded during source analysis. Originals go byte-for-byte to Assets/Art/Video/Victory/{VictoryLogo,VictoryCharacters}.webm. VideoClipImporter owns platform transcode/Keep Alpha. The existing first-use victory popup directly references both VideoClips, RawImages and popup-owned VideoPlayers. Two reusable ARGB RenderTextures exist only during celebration and release GPU storage on settlement/hide/teardown. Cached popup players prepare on demand. Native rendering and actual playback must verify transparency, synchronization, unscaled time, skip during preparation, owner disable/reopen, pause/resume and fallback. Playback failures never grant rewards or mutate progression. Current device playback is subject to explicit validation evidence.


Verified2026-11-25 in native Unity Editor playback. All18victory PlayMode cases passed, job48537aac19584870ab33a9df2d17b33b. Actual render-target readback proves decoded transparency, simultaneous advancement at timeScale0, retained final Logo and transparent final Characters. Early skip, owner disable/reopen, pause/resume and missing-clip fallback pass with existing reward/navigation cases. Read-only review approved. Project conventions pass with the existing Request advisory. The existing popup-profile root-child findings for Wallet HUD/Coin Reward Effects and known Test Framework teardown exception are recorded in the evidence. Physical iPhone playback remains unverified. [Video evidence](../Evidence/victory-video-celebration/README.md).


## Original video audio replacement (2026-11-25)

User requested both supplied original video soundtracks replace the old victory music after auditioning them. Enable each VideoClip audio track and route it through its own popup-owned 2D AudioSource so audio follows that video’s preparation, start, finish and skip. Use the existing Music setting (not Sound), with cached settings and authored volume0.65. Winning stops the background loop and does not play the legacy Victory.wav. Replay/next level/Home restore the existing loop. No duplicate WAV assets, new music loop or gameplay-state changes. Hidden/disposed/failed/preparing-cancelled videos leave no sound playing; pause/resume follows the existing video restart behavior, with settings reapplied on reopen.

Acceptance: native imported clips each expose one original audio track; both players route to nonlooping 2D sources, track output is nonzero during playback, Music toggles mute both immediately without restarting the videos, Sound does not mute them, tap/owner cancellation stops them, and old music never overlaps. Run focused victory plus GameAudio PlayMode regressions and conventions. Physical device playback/loudness remains unverified.

Verified2026-11-25: final25/25victory and GameAudio PlayMode cases passed, job e27e8ae490394e24be0a6eeb81f6cd02. Both native video tracks produced nonzero AudioSource output with timeScale0; Music mute/unmute without video restart, Sound independence, legacy music suppression and tap-stop passed. Native imports/source bindings read back correctly; conventions pass with existing advisory; read-only review approved. No new layout, resource key or standalone audio assets. Physical iPhone playback/loudness remains unverified. [Original audio evidence](../Evidence/victory-original-audio/README.md).


## Supplied cartoon star-arrival sequence (2026-11-26)

Import user-supplied 星星依次落框_卡通啵叮版.wav as Assets/Art/Audio/StarReward.wav, preserving original bytes for the three-star result. Source PCM mono48k/16-bit,1.40s; waveform arrival peaks at .36/.58/.80 match existing lead .12 + half-duration .24 and .22 stagger, so animation timing/layout remain unchanged. Derive one-/two-star variants from the same source ending .575/.795s, with25ms end fades before the next unearned strike; no new timbre or pitch. Bind three immutable variants in GameAudioLibrary.starRewards ordered1–3 through native APIs. Reuse one new GameAudioView sound source, Sound-controlled independently from Music, with no resources/dependency lookup on playback.

Begin audio only at RevealStars, selecting earnedStars; winning/celebration/showing an already-revealed popup cannot replay it. CancelStarEntrance/owner hide/reset stops this source, including a natural reverberation tail; settings off/pause stop it and unmute does not replay stale audio. Cache the existing rewardAudio reference; do not call Ensure or restart legacy music. Keep existing coin audio, claim rules and effects untouched. No scene/prefab/UI layout changes.

Verify actual reveal with1/2/3stars and distinct audible-count clip lengths, cancellation/reopen/mute/no late replay, paused-time animation, existing coin sounds and GameAudio regressions. Preserve a source audit and fade variant provenance. No physical-device listening claim.


Verified 2026-11-26: **15/15** focused star/coin/audio PlayMode cases passed, job `a072261ac905425ab0703519ed8d26d1`. Two new real-reveal tests first failed for missing Star Reward source (`a20fc742ef9044199edff7ee3526b213`). Source three-star WAV is byte-identical; derived one-/two-star clips have .575/.795s duration and25ms fades to zero before the unearned next strikes. Native bindings read1/2/3variants in that order with preload/PCM. Tests cover reveal-only trigger, earned-count clips, timeScale-zero star timing/bounce, owner cancellation/reopen, muted start/unmute/no replay and Sound-off; existing approved coin cue, once-only reward/navigation and GameAudio behaviors pass. No scene/prefab/layout/animation timing changes. Foundation/diff checks pass with existing ownership advisory, fast Play1/1preserved. No physical-device listening or full-suite claim. [Evidence](../Evidence/game-audio/supplied-star-sequence-2026-11-26.json).
