---
id: shop-purchase-popup
title: Shop purchase no-internet popup
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---

# Shop purchase no-internet popup

## Goal
Only the Starter Bundle and six coin purchase buttons inside Shop open the reference no-internet popup, replacing their former purchase-coming-soon notice.

## User-visible behavior
- Reuse the existing blue Settings Background, TitleBar, Close Sprite and MikadoBlack font. Retain the reference's literal Setting title, supplied red cross, brown No internet connection! message and supplied green/gold button labeled Continue.
- Use a cream inset with blue border: native CreamInset.asset Sprite reuses the existing Wallet/AmountPanel.png texture, sliced at 64 pixels on each border and tinted (1, 0.92, 0.78, 1). The existing Settings Inset remains unchanged.
- Center the popup over dimmed Shop. Continue and red close dismiss and return to the same Shop scroll position. Back/Escape routes to the same guarded close handler; physical keyboard/device Back input remains a manual check.
- All seven Shop purchase buttons open the same lazily loaded, cached popup. Repeated/stale input cannot duplicate instances or bypass settings/loading/modal gates.
- Block background navigation, wallet actions and scrolling while visible. Close releases only this popup's gate, never loading/settings gates.
- This is the requested placeholder presentation. No network detection, real payment, currency/inventory grant, setting change or save write is introduced.

## Out of scope
Buttons outside Shop, wallet plus buttons as triggers, settings Restore Purchases, actual IAP/network detection, other art/layout, gameplay, Foundation package modifications and Blender.

## Ownership and architecture
- Command: SetShopPurchaseOpenCommand owns MenuModel.ShopPurchaseOpen transient state.
- Model: MenuModel adds one observable nonpersistent flag.
- Existing command/system eligibility: navigation/wallet/settings entry also respects this flag; behavior otherwise unchanged.
- ViewControllers: MainMenuView.ShopPurchase owns loading, cache, routing and gate lifetime; ShopPurchasePopupView owns authored UI, close input and safe-area fitting. MainMenuView.Shop binds the seven triggers.
- Foundation: reuse UiPopupRouter Replace, the existing architecture and the existing layer/sorting owner. No package changes.

## State and persistence
No save schema/version/migration. Only the project Command mutates transient modal state; controllers send commands. Dependencies are cached during initialization.

## UI, prefab, scene, and Inspector impact
- New Resources prefab: Assets/Resources/Prefabs/UI/Popups/ShopPurchasePopup.prefab.
- Configurable Resources key: Prefabs/UI/Popups/ShopPurchasePopup on MainMenuView. MainMenuPage adds only this serialized string; no startup popup or Sprite hard reference.
- New direct Sprite images: Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/Error.png and ContinueButton.png, copied byte-for-byte from the user's originals. New native serialized Sprite CreamInset.asset references the existing Wallet/AmountPanel.png texture. Existing Settings art and Assets/Art/Fonts/MikadoBlack.otf are referenced in place.
- Popup root has CanvasGroup, DimBackground and PopupContent, with no Canvas. It mounts at existing Content/Layers/Popups and uses the menu's root Canvas/sorting. Replace mode, no Stack or gameplay pause.
- MainMenuView owns first-use Resources.Load, initialization/registration, cached instance, closing, unregistering and destruction at owner teardown. Failure destroys only the candidate, keeps the current page/modal/gates unchanged, shows an existing Toast and permits retry.
- Existing Shop hierarchy, offers, Sprite fitting and price text are protected; callback behavior changes. MainMenuPage's exact diff is only shopPurchasePopupResource. SettingsPopup and LevelSettingsPopup hashes are unchanged. No scene edits.

## Integrations and failure behavior
Works offline without SDK/network calls. Hidden Shop, loading, settings and an existing purchase modal reject opening. Missing/invalid Resources or host shows a nonblocking notice without changing page/gates. Reopen reuses one instance. Owner destruction releases owned state/subscriptions and unregisters. Loading also blocks stale Continue callbacks and popup controls; closing purchase does not release loading.

## Changed scripts and tests
- New: Assets/Scripts/Game/Commands/Menu/SetShopPurchaseOpenCommand.cs; Assets/Scripts/Game/ViewControllers/Menu/ShopPurchasePopupView.cs; Assets/Scripts/Game/ViewControllers/Menu/MainMenuView.ShopPurchase.cs; Assets/Scripts/Game/Editor/Menu/ShopPurchasePopupBuilder.cs.
- Updated: Models/Menu/MenuModel.cs; Commands/Menu/SelectMenuTabCommand.cs; Commands/Settings/SettingsCommands.cs; Systems/Menu/MenuNavigationSystem.cs; Systems/Wallet/WalletSystem.cs; ViewControllers/Menu/MainMenuView.Settings.cs, MainMenuView.Shop.cs and MainMenuView.cs, all under Assets/Scripts/Game.
- Tests: new Assets/Tests/PlayMode/ShopPurchasePopupPlayModeTests.cs; ShopCoinsPlayModeTests.cs and StarterBundlePlayModeTests.cs updated to the popup behavior.
- Unity-generated metadata accompanies new scripts/assets. No Foundation package, save schema, vendor SDK or Blender change.

## Performance considerations
Two supplied PNGs total 456886 bytes (about 446 KiB); CreamInset.asset is 4835 bytes and reuses an existing texture. Zero purchase popup instances before the first click, one cached afterward. No repeated dependency resolution/listener registration or per-frame hierarchy scans; fitting only recalculates on viewport/safe-area changes. Device texture memory and frame-time profiling were not performed.

## Acceptance criteria
- [x] Seven Shop purchase buttons open the reference presentation; outside controls preserve behavior.
- [x] Exact art/labels; centered and unclipped at 720x1560 and 1080x1920.
- [x] Continue/close dismiss; reopening reuses the instance and preserves balance, settings and scroll. Back/Escape implementation reviewed; physical input remains unverified as recorded below.
- [x] Background raycast/commands and stale callbacks blocked; loading/settings compose correctly.
- [x] Missing/invalid resource recovery and owner teardown verified; no startup hard reference/instance.
- [x] Project/prefab validation, compilation and focused regression pass. The separate full-suite failures are recorded without claiming a green full suite.

## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Project conventions | python3 Scripts/validate_game_foundation_project.py --project . | Passed, 0 warnings on 2026-11-20 |
| Unity compilation | Editor state and Console | Not compiling, MainMenu idle after tests; Console error query returned 0 entries |
| Focused PlayMode | Job e771b3c48f4e45a69030bae9d363ee22 | 6/6 passed: 3 popup tests plus existing coin, Starter Bundle and header tests |
| EditMode regression | Job d9fb866f72b54464a44397dc274ae0ba | 53/53 passed |
| Full PlayMode regression | Job 4113676aafe94d6ab897a5887451c4c5 | 35 total, 33 passed, 2 failed; details below |
| Runtime/assets | Exact prefab/readback, two portrait screenshots, protected hashes and prefab diff | Popup Valid=True, Issues=0; exact labels/art; no Canvas; inactive prefab root; one new MainMenu resource string only |
| Lifecycle/failure/gates | Real pointer, all seven offers, outside controls, direct callbacks, missing/invalid Resources, missing host, retry, teardown and loading composition | Passed in focused tests |
| Performance | Startup instance count, cached instance ID, dependency/listener review | Lazy load and reuse passed; no device memory/performance claim |

## Verification evidence (2026-11-20)
- Red-first job 34394d2c86194bff91837acbbbffcc44 failed on the missing popup before implementation.
- Final focused job e771b3c48f4e45a69030bae9d363ee22: 6/6 passed, 20.37 seconds. Popup tests are OnlyShopPurchaseShowsModalAndContinueRestoresShop, MissingResourcesRetryAndTeardownReleasesOnlyOwnedGate and PortraitPresentationFitsAndDismissPreservesScroll.
- Final EditMode job d9fb866f72b54464a44397dc274ae0ba: 53/53 passed.
- Final full PlayMode job 4113676aafe94d6ab897a5887451c4c5: 33/35 passed, no skipped tests, 77.52 seconds. ExtraStoragePlayModeTests.FifthLevelStillShowsTheExistingAdControls and ExtraStoragePlayModeTests.SixthLevelUnlocksEachExtraAndRestartRestoresTheButtons failed the Locked Order raycast assertion (no hits). The same two failures were recorded in the preceding Starter Bundle full-suite job f3be7364203a4abe85d2ca0d10410edd, before this popup implementation. These Level05/Level06 paths are outside this change and were not repaired. This establishes an earlier observed baseline for this popup change, not a claim about their original cause.
- Screenshots: /Users/zhangshuai/Documents/ChatGPT/Hunt/ShopPurchasePopupUI/PurchasePopup-720x1560.png and PurchasePopup-1080x1920.png. Both portrait renders visually inspected, including final cream inset.
- Test job JSON, protected hashes and backup prefab comparison are preserved in /Users/zhangshuai/Documents/ChatGPT/Hunt/ShopPurchasePopupUI. Original backups remain under /private/tmp/clutter-shop-popup/backup.
- Exact protected SettingsPopup and LevelSettingsPopup hashes match the pre-change manifest. MainMenuPage's only serialized change is shopPurchasePopupResource: Prefabs/UI/Popups/ShopPurchasePopup.
- read_console after the full run returned 0 error entries. New GetModel calls occur only in popup initialization and Command execution setup.

## Remaining manual checks
- Physical Escape/Android Back dispatch, device touch/notch rendering and real-device memory/frame-time profiling were not exercised. Back/Escape's Update handler uses the same loading-guarded CloseFromInput path as Continue/close, checked by source review only.
- Actual connectivity, store SDK and checkout are outside this presentation task. This popup does not claim to detect the network.

## Definition of Done
- [x] Ownership, assets, impacts and failure paths match implementation.
- [x] Acceptance, compile, conventions and focused runtime checks have evidence.
- [x] Remaining device/input checks and unrelated full-suite failures reported accurately.
- [x] Verified denotes this feature's tested boundary, not a green full project suite or device/store certification.

## Decision log
- 2026-11-20: User explicitly limits triggers to purchase buttons inside Shop. Reference text retained literally, including Setting title. Other purchase-related controls are not triggers.
- 2026-11-20: Existing Settings Inset is blue, so the new popup uses a native cream Sprite referencing the wallet texture instead of modifying existing Settings assets.

## 2026-11-27 purchase integration

The former click-time placeholder policy is superseded by [shop-iap.md](shop-iap.md). Only actual purchase initialization/payment/persistence failures open this existing popup. Purchases in progress, successful purchases and user cancellations do not open it. The runtime message is now Purchase failed!; retain the existing authored art, Setting title, close/Continue controls, Resources lifecycle and modal gates. Hidden bundles no longer have purchase callbacks.
