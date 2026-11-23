---
id: level-settings
title: In-level settings rail
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-19
---

# In-level settings rail

> 2026-11-20: The earlier Exit-placeholder/no-op statements below describe the original settings-only release. They are superseded by [level-quit-confirmation.md](level-quit-confirmation.md): the existing red Exit now opens the supplied quit confirmation. Toggle behavior and rail geometry are preserved.

## Goal

Replace the old gameplay settings entry with a bottom-right quick settings menu.

## User-visible behavior

## Goal

Replace the old gameplay settings entry with a bottom-right quick settings menu.

## User-visible behavior

Replace the old header gear and its mid-round restart prompt with a bottom-right gear in the shared gameplay view. Match the supplied layout with darkened background and bottom-up Exit, Music, Haptics, Sound. Exit is a visual placeholder. The gear, backdrop and Escape dismiss. The board and HUD are gated while open. Result and retry flows remain available on round completion.

## Ownership and architecture

## Ownership and architecture

FirstLevelView owns the scene-local gear and lazily loads `Prefabs/UI/Popups/LevelSettingsPopup` using Resources. The gear sprite is loaded from `Sprites/UI/LevelSettings/Gear`. The popup is reused under the existing Popups layer via UiPopupRouter Replace; no separate Canvas. PortraitScale aligns gear and popup rail to the safe bottom right and fits the backdrop to the full canvas. Missing art disables the related entry or leaves gameplay available with a notice. Scene unload unregisters and clears the settings gate.

The current settings commands and UserSettingsModel own toggles and persistence shared with MainMenu. The existing green art and SettingsOffSlash are reused; no save migration or audio integration. Exit art is a direct Sprite reference in the popup. No level data changes.

## Out of scope

Exit behavior and new audio or haptic playback.

## Acceptance criteria

- The old gear and its restart confirmation entry are removed from the shared gameplay view.
- The new rail follows the supplied order, uses a full-screen dim and blocks underlying input.
- The three toggles use the existing preferences. The red exit icon is a placeholder.

## Verification matrix

| Area | Evidence |
| --- | --- |
| Runtime and regressions | 23/23 PlayMode tests passed. The new test verifies real gear and Music clicks, relative button order and on-screen bounds, board and HUD gates, Exit no-op, modal reuse, scene cleanup, and shared settings state on returning to MainMenu. Retry tests now use the result modal. |
| Visual | Level 1 Unity screenshot inspected. Physical device safe areas remain untested. |
| Asset | Unity popup validator passed with zero issues. |

## Definition of Done

Implement shared screen, preserve end-of-round replay, pass convention and runtime validation, and install the verified asset and code in the live project.
## Out of scope

Exit behavior and new audio or haptic playback.

## Acceptance criteria

- The old gear and its restart confirmation entry are removed from the shared gameplay view.
- The new rail follows the supplied order, uses a full-screen dim and blocks underlying input.
- The three toggles use the existing preferences. The red exit icon is a placeholder.

## Verification matrix

| Area | Evidence |
| --- | --- |
| Runtime and regressions | 23/23 PlayMode tests passed. The new test verifies real gear and Music clicks, relative button order and on-screen bounds, board and HUD gates, Exit no-op, modal reuse, scene cleanup, and shared settings state on returning to MainMenu. Retry tests now use the result modal. |
| Visual | Level 1 Unity screenshot inspected. Physical device safe areas remain untested. |
| Asset | Unity popup validator passed with zero issues. |

## Definition of Done

Implement shared screen, preserve end-of-round replay, pass convention and runtime validation, and install the verified asset and code in the live project.

Live project compiled successfully. Convention validation reports zero warnings. The installed popup was read back and validated in Unity.
