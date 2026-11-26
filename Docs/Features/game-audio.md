---
id: game-audio
title: Supplied background music and collection feedback
status: Verified
owner: Project
created: 2026-11-24
updated: 2026-11-26
---

# Supplied background music and collection feedback

## Goal

Make the five user-supplied audio files audible through the existing music/sound settings and current gameplay presentation. File mapping is explicitly chosen by the user, regardless of filename wording.

## User-visible behavior

- MainMenu (all tabs) and Gameplay share the looping BackgroundLoop track; ordinary scene transitions do not restart or duplicate it.
- Accepted Order pickup plays CorrectPickup immediately when the visual flight starts. Accepted Stash pickup plays StashPickup. Ignored, blocked, modal-gated or repeated busy clicks do not play these clips.
- A completed receiving order plays BasketComplete at the matching item arrival, including a completing automatic stash transfer. Never interpret a full temporary tray as a completed receiving basket.
- When victory is presented, stop the regular loop and play both original video soundtracks once with their respective animations. Tapping through to settlement stops them. Video restart after owner reopen/pause resumes the celebration and audio together. Return to the regular loop on replay, next level or Home. Both victory tracks are controlled by Music; three collection effects by Sound.
- Music off pauses the current track; on resumes it without replaying an already finished victory. Sound off stops existing effects and suppresses new ones. Background suspension pauses music and discards short effects, resuming the chosen track on return.

## Out of scope

No other supplied-directory files, new UI/haptic features, click sound for blocked items, audio mixer redesign, save schema changes, dynamic soundtrack or Foundation package changes.

## Ownership and architecture

GameAudioLibrary is immutable authored project data under Models/Audio. GameAudioView under ViewControllers/Audio owns Unity AudioSources and persistent presentation lifetime, caches UserSettingsModel during initialization/rebinding, and renders its Music/Sound settings. MainMenuView initializes the shared player; FirstLevelView caches it and calls presentation cues only at accepted pickup/arrival/result/restart boundaries. No new gameplay rules, Model mutations, Commands, Systems or architecture registration. Existing Commands remain authoritative for gameplay and setting persistence. The audio presenter rebinds once per scene/architecture change and unregisters old listeners.

## State and persistence

Existing UserSettingsRepository and toggle Commands are unchanged. Only presentation playback state (current track, started/paused state and once-per-round victory latch) is added. No user save migration or real save mutations in verification; new tests use MemorySaveStore.

## Assets, scene and Inspector impact

Copy only the five selected originals byte-for-byte into Assets/Art/Audio/{BackgroundLoop.mp3,BasketComplete.wav,Victory.wav,StashPickup.wav,CorrectPickup.wav}. A small native ScriptableObject at Assets/Resources/Audio/GameAudio.asset directly references them; typed Resources key Audio/GameAudio, loaded once and cached. Long loop uses streaming Vorbis; short cues preload/decompress. Default music volume .35, victory .65, effects .8 (authored library values). One DontDestroyOnLoad Game Audio root with four 2D AudioSources (Music, Correct Pickup, Stash Pickup, Basket Complete); no new Canvas, layer, raycast or prefab. MainMenu had no AudioListener; add exactly one to its existing camera through native APIs, retaining the existing Gameplay listener. The MainMenuBuilder camera factory also retains this listener on future scene generation; no production UI regeneration is performed. Preserve all other scene data, UI fitting, authored callbacks and per-level art/configuration. Existing Pages/Popups gates decide whether a pickup can start; audio creates no input gate. Player/scene teardown unregisters settings and scene subscriptions and stops sources. Missing library/clips logs a targeted warning and remains silent without blocking gameplay; next initialization can retry the library.

## Failure, lifecycle and performance

No network/SDK/update dependency. Ordinary Settings do not interrupt the loop except explicit Music toggle. No per-frame dependency lookup, scene scan, resource load, allocation or new source on each cue. One AudioSource time-sample read per playing frame preserves progress when its parent is deactivated; root reactivation restores after child activation, preserving the finished-victory latch. Existing source playback supplies overlap among independent cues. Repeated same short cue restarts that source. Scene navigation and replay clear victory mode, not normal loop time. Application pause/focus handling preserves music and prevents stale short cues after resume. Editor background execution remains usable for tests.

## Acceptance criteria

- [x] Exact supplied files and native importer/Resources references verified.
- [x] MainMenu/Gameplay share one looping player, respecting persistent independent Music/Sound preferences.
- [x] Real accepted pickups choose correct/error sound; no extra sound on rejected/busy clicks.
- [x] Primary and automatic completing arrivals play box-full sound; ordinary arrivals do not.
- [x] Victory plays once; reopen does not replay; replay/navigation restores the normal loop.
- [x] Suspend/disable/rebind/destruction do not leak listeners or duplicate sources.
- [x] Meaningful focused PlayMode regression, settings/gameplay regressions, Unity compile and convention checks pass.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Assets | Source hashes, native clip duration/load type and exact library bindings | Passed: 5 exact source hashes, streaming loop and preloaded PCM short clips |
| Playback | AudioSource clip/loop/isPlaying/time continuity through actual scenes and settings | Passed in new audio PlayMode tests |
| Gameplay | Actual pointer pickups, completing primary/automatic flights and victory presentation | Passed: real accepted clicks and primary/automatic arrival cues |
| Lifecycle | Pause/resume, owner reopen, reset and duplicate-root checks | Passed, including root deactivation and finished victory non-replay |
| Regression | Focused new PlayMode tests and existing settings/courtyard regressions | 11/11 PlayMode and 4/4 EditMode passed |
| Conventions / compile | Project validator, Console, changed-file dependency lookup review | Passed with existing ownership advisory; no compiler errors; separate known Test Runner exit exception recorded |

## Definition of Done

- [x] Supplied mapping and ownership recorded.
- [x] Meaningful tests fail before implementation.
- [x] Runtime and native assets implemented within scope.
- [x] Focused playback/gameplay/lifecycle and regression checks pass.
- [x] Evidence, limitations and Git commit recorded.

## Final evidence and limits

Docs/Evidence/game-audio records exact supplied-file hashes, native Resources clip GUID bindings, original waveform non-silence statistics, import/load modes, test job IDs and independent review. Initial missing-host regression failed before implementation; root-activation regression failed before its repair. Final verification:11/11 PlayMode (e4cd76f70f524e67b49b9e302dca9abe) and4/4 EditMode (03552fc657df424b98600d7aec3cf31d). All dependency resolution in changed files is confined to existing Awake/Start or audio initialization/rebinding; no gameplay state mutation was added.

Native MainMenu save also serializes an equal-to-prefab default HomeBackground width0 override; its authored layout is unchanged. MainMenu and Gameplay each read back exactly one enabled AudioListener. Existing per-level assets, art, settings save format and all Foundation packages remain unchanged. Normal playback owns only four reused AudioSources and one tiny library; the long loop streams instead of decoding the full track. No recurring resource/dependency lookup or cue-time source allocation. Actual loudness balance on device speakers/headphones remains an audition task; automated tests verify playback state and supplied waveforms, not subjective listening. The existing Test Framework1.1.33 BackgroundWatcher exception on Play Mode exit is documented separately from successful gameplay assertions and compilation.


## Original video audio replacement (2026-11-25)

User requested both supplied original video soundtracks replace the old victory music after auditioning them. Enable each VideoClip audio track and route it through its own popup-owned 2D AudioSource so audio follows that video’s preparation, start, finish and skip. Use the existing Music setting (not Sound), with cached settings and authored volume0.65. Winning stops the background loop and does not play the legacy Victory.wav. Replay/next level/Home restore the existing loop. No duplicate WAV assets, new music loop or gameplay-state changes. Hidden/disposed/failed/preparing-cancelled videos leave no sound playing; pause/resume follows the existing video restart behavior, with settings reapplied on reopen.

Acceptance: native imported clips each expose one original audio track; both players route to nonlooping 2D sources, track output is nonzero during playback, Music toggles mute both immediately without restarting the videos, Sound does not mute them, tap/owner cancellation stops them, and old music never overlaps. Run focused victory plus GameAudio PlayMode regressions and conventions. Physical device playback/loudness remains unverified.

Verified2026-11-25: final25/25victory and GameAudio PlayMode cases passed, job e27e8ae490394e24be0a6eeb81f6cd02. Both native video tracks produced nonzero AudioSource output with timeScale0; Music mute/unmute without video restart, Sound independence, legacy music suppression and tap-stop passed. Native imports/source bindings read back correctly; conventions pass with existing advisory; read-only review approved. No new layout, resource key or standalone audio assets. Physical iPhone playback/loudness remains unverified. [Original audio evidence](../Evidence/victory-original-audio/README.md).


## Blocked-click and basket-completion sounds (2026-11-26)

User mapping: supplied `改编音效套件/sfx_fail.wav` plays only when an actual board click returns Covered (item remains stationary/blocked, existing shake and notice retained). Supplied `sfx_complete.wav` replaces BasketComplete at the existing receiving-basket completing arrival, including automatic stash transfer. This supersedes the original blocked-click exclusion. Correct/stash/music/victory mapping and timing remain unchanged.

Copy fail byte-for-byte to Assets/Art/Audio/BlockedPickup.wav; replace Assets/Art/Audio/BasketComplete.wav byte-for-byte while preserving its GUID. Extend the existing GameAudioLibrary with blockedPickup, bind through native Unity APIs, and reuse one additional 2D AudioSource owned by GameAudioView. Existing Sound toggle, pause/disable/scene cleanup govern the new cue; no gameplay model writes, scene/UI edits or recurring dependency lookup. Existing Resources key Audio/GameAudio and first-use/cached lifetime remain unchanged.

Verification: exact source hashes and imported clips/library; real covered-item click keeps item present and plays only blocked sound; Sound off and pause suppress/stop it; existing pickup/completing-arrival/audio lifecycle suite passes. No UI adaptation checks required for audio-only changes. Physical speaker balance remains an audition task.


Verified 2026-11-26: GameAudioPlayModeTests **7/7 passed**, job `568a84be50924d3ca8d49e3c9905c4b3`, including actual blocked click, item retention, independent effect selection, Sound toggle and pause behavior, plus existing main/automatic completed arrivals, music and lifecycle checks. Both WAV assets match supplied bytes exactly; BasketComplete GUID is preserved. Native library binding/importers read back: BlockedPickup 0.683s, BasketComplete 0.840s, preloaded DecompressOnLoad. No scene/UI changes. One extra reused AudioSource; no per-click allocations or dependency lookups. Foundation checks pass with existing ownership advisory; physical-device listening remains unverified. [Replacement evidence](../Evidence/game-audio/blocked-and-complete-2026-11-26.json).


## Warm blocked cue and shared UI click (2026-11-26)

Replace BlockedPickup.wav byte-for-byte with the approved AudioPreviews/blocked-pipa-soft-preview.wav, preserving its GUID and covered-item trigger. Add supplied 按钮点击音效.wav as Assets/Art/Audio/ButtonClick.wav, native preloaded PCM binding buttonClick in existing Resources Audio/GameAudio. Add one reused 2D AudioSource; retain volume/settings/pause/cleanup policy.

Bind accepted Unity Button.onClick once through project-owned UiButtonSound; the component holds its Button listener until destruction and calls the already initialized audio player's static presentation entry without resource/model/scene lookup. Existing UiMotion binding covers gameplay/dynamic tools/popups/Continue; explicitly attach sound to all five navigation Buttons excluded from press animation, and to developer button factories. Do not alter navigation layout/motion or accept a UI click on pointer down. Disabled/rejected/cancelled gestures produce no onClick and no audio. Existing Button interaction gates remain authoritative. Sound off stops/suppresses UI audio; Music remains independent. Missing audio host/clip is silent and cannot block the button action. No native scene/prefab changes, save writes or startup scan.

Verify source bytes and native binding, actual nav/settings/gameplay Buttons and keyboard submit, cancellation/disabled behavior, Sound/pause suppression, reused source lifetime and existing blocked/collection/music regressions. No UI layout sweep is required for this audio-only change. Physical-device volume balance is unverified.


Verified 2026-11-26: **13/13** GameAudio and UiMotion PlayMode cases passed, job `589105acb2af4fe3bd356d2ff7c1db14`. Actual accepted five-tab navigation, keyboard submit, gameplay gear/popup action play the supplied click; disabled/cancelled presses stay silent, Sound controls playback independently of Music, and pause stops it. Existing blocked/collection/box-arrival/music/lifecycle and button/popup motion tests remain passed. The initial new test failed for missing Button Click source before implementation (`40baa53891f049c18219286c07ebce89`). Both imported WAV bytes exactly match approved sources, BlockedPickup GUID is preserved, and native binding reads 0.11s ButtonClick / 0.72s BlockedPickup. No scene/prefab/layout change. Project conventions and diff checks pass with the existing ownership advisory; fast Play settings remain 1/1. Only initialization resolves UserSettings; accepted UI callbacks use the existing static audio host without lookup/load. Six reused AudioSources total, one listener component per bound button. Physical-device volume balance remains unverified. [Evidence](../Evidence/game-audio/pipa-and-ui-click-2026-11-26.json).


## Approved first-version coin collection audio (2026-11-26)

User selects the first preview: soft flying sound, successive incoming-coin chimes and final confirmation. Copy AudioPreviews/VictoryEffectsV1/victory-coins-flight-v1.wav byte-for-byte to Assets/Art/Audio/CoinReward.wav; do not import crisp v2 or star sounds. Bind coinReward in existing Resources Audio/GameAudio through native APIs, preload/decompress PCM. Reuse one additional GameAudioView 2D sound source, volume governed by existing Sound preferences, independently of Music.

VictorySettlementPopupView caches GameAudioView at coin-reward initialization and starts the clip only when a valid nonempty PlayCoinReward actually starts the six-coin animation. Existing claim command/duplicate guard remains authoritative; clicks after a consumed reward only navigate. Cancel an active flight on owner disable/teardown and stop this cue; natural completion leaves the last short audio decay free to finish, preserving existing 1.365s visual/navigation timing while the 1.48s file tail decays. Audio settings/pause stop short effects without resuming a stale cue. No layout, scene, prefab, reward amount or save-schema changes. No runtime dependency lookup or source creation per reward.

Verify real Continue trigger (not stars/win/show), selected source bytes, no restart from duplicate claim clicks, active-flight interruption stop, Sound mute/suppress/no late replay, unchanged wallet reward/coin flight and existing audio lifecycle regressions. No physical-device listening claim.


Audio binding detail: popup initialization caches GameAudioView.Current, an existing-instance accessor with no initialization/lookup. It deliberately does not call Ensure, so entering victory cannot reselect the ordinary background loop after PlayVictory silenced it.


Verified 2026-11-26: **13/13** selected PlayMode cases passed, job `857177d8bdb74c0183cff741ec06d16f`. Two new tests first failed for the absent Coin Reward source (`1a2093752ef34ee383c83de299a46554`). Actual Continue now plays the first approved 1.48s clip with coin animation; win/reveal do not. Duplicate clicks do not restart it; owner interruption stops it; muted starts and unmute do not replay stale sound; Sound-off stops active playback; timeScale zero and Music independence pass. Existing30-coin persistence/claim-once, flight/cancellation/reopen, button/blocked/collection/music lifecycle tests pass. WAV bytes exactly match first preview; native preload/PCM binding authored, no v2/star sound imported. No scene/prefab/layout change; original1.365s visual/navigation rhythm retained with natural short audio tail. Cached Current avoids restarting legacy music at victory setup. Foundation/diff checks pass with existing ownership advisory; fast Play 1/1 retained. No physical-device listening or full-suite claim. [Evidence](../Evidence/game-audio/first-coin-reward-2026-11-26.json).


## Supplied cartoon star-arrival sequence (2026-11-26)

Import user-supplied 星星依次落框_卡通啵叮版.wav as Assets/Art/Audio/StarReward.wav, preserving original bytes for the three-star result. Source PCM mono48k/16-bit,1.40s; waveform arrival peaks at .36/.58/.80 match existing lead .12 + half-duration .24 and .22 stagger, so animation timing/layout remain unchanged. Derive one-/two-star variants from the same source ending .575/.795s, with25ms end fades before the next unearned strike; no new timbre or pitch. Bind three immutable variants in GameAudioLibrary.starRewards ordered1–3 through native APIs. Reuse one new GameAudioView sound source, Sound-controlled independently from Music, with no resources/dependency lookup on playback.

Begin audio only at RevealStars, selecting earnedStars; winning/celebration/showing an already-revealed popup cannot replay it. CancelStarEntrance/owner hide/reset stops this source, including a natural reverberation tail; settings off/pause stop it and unmute does not replay stale audio. Cache the existing rewardAudio reference; do not call Ensure or restart legacy music. Keep existing coin audio, claim rules and effects untouched. No scene/prefab/UI layout changes.

Verify actual reveal with1/2/3stars and distinct audible-count clip lengths, cancellation/reopen/mute/no late replay, paused-time animation, existing coin sounds and GameAudio regressions. Preserve a source audit and fade variant provenance. No physical-device listening claim.


Verified 2026-11-26: **15/15** focused star/coin/audio PlayMode cases passed, job `a072261ac905425ab0703519ed8d26d1`. Two new real-reveal tests first failed for missing Star Reward source (`a20fc742ef9044199edff7ee3526b213`). Source three-star WAV is byte-identical; derived one-/two-star clips have .575/.795s duration and25ms fades to zero before the unearned next strikes. Native bindings read1/2/3variants in that order with preload/PCM. Tests cover reveal-only trigger, earned-count clips, timeScale-zero star timing/bounce, owner cancellation/reopen, muted start/unmute/no replay and Sound-off; existing approved coin cue, once-only reward/navigation and GameAudio behaviors pass. No scene/prefab/layout/animation timing changes. Foundation/diff checks pass with existing ownership advisory, fast Play1/1preserved. No physical-device listening or full-suite claim. [Evidence](../Evidence/game-audio/supplied-star-sequence-2026-11-26.json).
