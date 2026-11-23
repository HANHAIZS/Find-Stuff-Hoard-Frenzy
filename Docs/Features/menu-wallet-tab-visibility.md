---
id: menu-wallet-tab-visibility
title: Per-tab wallet visibility
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---
# Per-tab wallet visibility

## Goal
Hide the requested wallet groups according to the active menu tab.

## User-visible behavior
Home shows both currency groups. Shop shows Coins and hides Energy. Rank, Team and Levels hide both groups. A group includes its icon, amount/countdown and plus button. Returning Home immediately restores the existing groups and current values. Repeated tab changes must not clone objects or leave hidden input targets.

## Out of scope
Wallet balance/recovery rules, saves, progression, Shop purchase flow, art, layout, scenes, prefabs, loading/startup behavior, Foundation packages and Blender.

## Ownership and architecture
Existing MainMenuView presentation owns active state, using its cached walletCoins/walletEnergy references and selected tab. No Model/System/Command or save schema change. Existing wallet listeners reject callbacks while their own control is inactive. Model updates and recovery continue even when groups are hidden.

## UI, assets and lifetime
Existing Content/Layers/Pages/SafeArea/WalletHud/Coins and Energy groups in MainMenuPage are reused. Visibility is rendered during initial page selection and tab changes. No asset creation, Resources change, hierarchy change, Canvas/sorting change or popup/input-gate change. Existing settings/loading/purchase gates still apply. Scene lifetime and subscription cleanup unchanged.

## Failure, offline and performance
No network or new failure path. Initial selected tab and scene reentry receive the same rule. Cached references and two SetActive calls per page render; no additional frame loop, lookup or subscriptions. No balance/save mutation from visibility changes.

## Acceptance criteria
- [x] All five pages match the visibility matrix on initial load and tab changes.
- [x] Hidden controls do not raycast or accept stale UI callbacks; Home/Shop visible controls still work.
- [x] Return Home restores current values and the same instances; model updates continue while hidden.
- [x] Existing page/header/Shop/wallet tests, compile and validator checked.

## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Visibility/input/reentry | New PlayMode regression | Passed, all five tabs and initial Rank/Shop reentry |
| Existing pages/header/wallet | Updated expected visibility and full test suites | EditMode 55/55; PlayMode 37/39 with two previously observed failures |
| Assets/compile/conventions | Hash audit, Console and project validator | Prefab unchanged, 0 Console errors, 0 convention warnings |

## Definition of Done
- [x] Scope and ownership match implementation.
- [x] Acceptance evidence and any unrelated regression failures reported.
- [x] Manual device checks remain explicitly unverified.

## Decision log
- 2026-11-20: Treat requested coin/energy icons as entire corresponding HUD groups, including amounts and plus controls. Home retains both groups; Shop retains Coins.

## Verification evidence (2026-11-20)
- Red-first PlayMode job 95194b2726da46c9b3b962002e17005b failed on Rank Coins remaining active before implementation.
- Full PlayMode job b8490445a86c42609c7e6aa69b58fd80: 39 total, 37 passed, 2 failed. CurrencyGroupsFollowTabsAndRestoreCurrentValuesWithoutDuplicateControls passed and covers all five tabs, hidden raycasts/stale callbacks, visible Coins addition, same-instance reuse, current balances and initial Rank/Shop scene reentry. Existing wallet, Rank, Team, Shop header, Shop purchase and startup tests also passed.
- The two full-suite failures remain ExtraStoragePlayModeTests.FifthLevelStillShowsTheExistingAdControls and ExtraStoragePlayModeTests.SixthLevelUnlocksEachExtraAndRestartRestoresTheButtons, with the same Locked Order raycast/no-hit assertions observed before this change. No Level05/Level06 repair or production changes were made.
- Final full EditMode job 35aa49f9799b41109c1d2e27bf8a715e: 55/55 passed. An intermediate run 809e13d1cc0e417e931902354627a322 exposed a stale MainMenu-first build assertion from the preceding startup task. MainMenuTests now verifies Startup first, MainMenu second, both enabled and the Startup prefab; no startup runtime/configuration was changed in this task. The prior startup spec records this evidence correction.
- Project validator passes with 0 warnings. Unity Console error query returned 0 entries after runtime tests; final check recorded alongside completion.
- MainMenuPage.prefab is byte-identical to the pre-change backup, SHA256 ccd350bcd1a6e1918f1f9c0714a4c9ad4dcf944edca07c1fb7fd717ba582bc9a. No prefab, scene, Sprite or asset authoring edits were needed.
- Rank, Team, Levels and Shop-Awning screenshots at 720x1560 and 1080x1920 are preserved under /Users/zhangshuai/Documents/ChatGPT/Hunt/WalletTabVisibilityUI. The four 720x1560 screenshots were visually inspected and match the requested visibility. Existing page/header capture tests cover both portrait sizes.
- Changed runtime files: Assets/Scripts/Game/ViewControllers/Menu/MainMenuView.cs calls visibility rendering on initial/tab page render; MainMenuView.Wallet.cs toggles cached group objects and guards inactive UI callbacks. No additional dependency lookup or update loop added.
- Tests updated: Assets/Tests/PlayMode/MainMenuPlayModeTests.cs (new regression), RankPagePlayModeTests.cs and TeamPagePlayModeTests.cs (new expected visibility), plus the startup assertion correction in Assets/Tests/EditMode/MainMenuTests.cs.
- Recovery/balance/save rules and direct project Commands remain available while controls are hidden. Hidden presentation does not stop model subscriptions or recovery. No physical-device verification was performed.
