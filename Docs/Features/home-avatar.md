---
id: home-avatar
title: Home avatar button
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-21
---
# Home avatar button
## Goal
Place the supplied avatar at the upper-left of HOME, matching the reference header spacing and supporting the existing press/rebound animation.
## User-visible behavior
Show a124×124 avatar centered94 units from the safe left edge and132 below its top, left of the existing coin HUD. The latest reference moves it slightly right/down and reduces its size from128. Preserve the source aspect ratio. Only HOME shows the avatar. Press shrinks it and release rebounds through the existing UiButtonPress. No profile screen or click action was requested; the button only provides visual feedback. Preserve currency values and existing header positions.
## Out of scope
Profile editing, new popup, account/save data, wallet/settings behavior, other tabs' layout and navigation animations.
## Ownership and architecture
MainMenuView caches a serialized Button and renders HOME-only visibility with existing page selection. UiMotion.BindButtons binds the existing press helper during Awake; Pages modal/loading CanvasGroup gates continue to own eligibility. No model, command, save or dependency lookup is added.
## Assets and lifecycle
Copy source bytes unchanged to Assets/Sprites/UI/MainMenu/Home/Avatar.png, import as Sprite. MainMenuAvatarBuilder uses native Editor prefab APIs to add Content/Layers/Pages/SafeArea/AvatarButton to Assets/Prefabs/UI/MainMenuPage.prefab and bind the field. Keep other serialized content/references unchanged and back up the prefab outside Assets first. The direct Sprite reference and button follow the existing menu scene lifetime; no new Resources key, Canvas, Update loop or runtime allocation.
## Acceptance criteria
- [x] Supplied avatar appears in HOME upper-left without overlapping coins, energy or gear.
- [x] Press/release animation works; modal/loading gates block input.
- [x] Other tabs hide it and returning HOME reuses the same instance.
- [x] Native prefab validation, two portrait captures, compile and focused runtime checks pass.
## Verification matrix
| Boundary | Verification | Result |
| --- | --- | --- |
| Layout/art | Source hash, native Sprite/readback,720×1560 and1080×1920 captures | Verified |
| Input/visibility | Actual pointer down/up, gated input, tab roundtrip | Verified |
| Regression | Related menu/header tests and Python conventions | Verified |
## Definition of Done
- [x] Ownership, direct asset reference and scope recorded.
- [x] Runtime and portrait evidence inspected.
- [x] Checks and remaining device limits reported.

## Evidence and limits (2026-11-21)
Native MainMenuAvatarBuilder completed in the already-open Unity2022.3 editor; its prefab validator passed. Source PNG hash matches the imported copy. MainMenuPage.prefab was backed up before native authoring; existing wallet/header transforms were preserved. Runtime binding is optional for older prefab instances and adds no dependency lookup or frame work.

Evidence directory: /Users/zhangshuai/Documents/ChatGPT/Hunt/HomeAvatarUI. authoring-complete.txt records successful native prefab authoring. verification-complete.txt records actual Play Mode checks: pointer-down scale shrinks, pointer-up restores within0.001; all four non-Home tabs hide the avatar; Home return reuses the instance; Settings gates avatar input and restores it on dismissal. Both720×1560 and1080×1920 screenshots were rendered and visually inspected; the avatar stays left of the coin icon without screen-edge overlap. Existing Pages CanvasGroup also owns loading gating; no separate avatar callback bypass is introduced. Verification scripts are archived outside Assets and removed from the project after execution.

The first CLI authoring attempt was blocked by the existing editor's project lock; no second editor was forced open and no lock was removed. Native editor refresh completed the work instead. Python project validation passes with0 warnings. This is a focused runtime verification, not a new full-suite test run. Device-specific cutouts and physical touch feel remain unverified. Changed runtime code is limited to the cached serialized homeAvatar field and HOME-only RenderPage visibility; existing UiButtonPress supplies the press/rebound. No new profile behavior, save data, Canvas, resource loader or subscription.

## Layout refinement (2026-11-21)
Latest reference applied through native prefab authoring: AvatarButton moves from(86,-124) to(94,-132) and reduces from128×128 to124×124. Wallet/energy/gear transforms and runtime press logic are untouched. Native prefab validation passed and the new1080×1920 actual Play Mode capture was visually inspected. Evidence: /Users/zhangshuai/Documents/ChatGPT/Hunt/HomeAvatarLayout (prefab backup, native-readback.txt, complete.txt, Home-preview.png). The first authoring attempt hit a Play Mode transition guard and made no prefab change; the native retry completed. Temporary runner was archived outside Assets after capture. Python convention validation passes with0 warnings. No full-suite or new click-animation regression run is claimed for this layout-only change. An existing Console NullReferenceException was visible in the editor; its origin was not established in this narrow layout task, so no clean-console claim is made.
