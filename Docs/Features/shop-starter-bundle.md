---
id: shop-starter-bundle
title: SHOP Starter Bundle special offer
status: Verified
owner: Project
created: 2026-11-20
updated: 2026-11-20
---

# SHOP Starter Bundle special offer

## Goal
Add the supplied Starter Bundle immediately above the existing six coin offers, following the user's portrait Shop reference.

## User-visible behavior
- Existing Shop awning, heading, wallet and bottom navigation remain fixed; offers scroll vertically below the awning.
- Supplied orange Special Offers banner; cream/orange Starter Bundle card; coin pile on left with 4000 at its lower right.
- Two inset panels side by side on upper right. Left has fan, arrows, freeze timer and magnet in a 2x2 grid, each ×2. Right has unlimited energy and 15m at lower right.
- Supplied red/gold badge overlaps upper-left corner with 80% OFF. Footer reads Starter Bundle; supplied green purchase button at lower right reads $7.99.
- Six existing coin offers retain quantities, prices, Sprite fitting and purchase behavior below the bundle.
- Purchase uses existing Purchases coming soon. notice; no payments or rewards. Hidden Shop, settings and loading reject callbacks.

## Out of scope
Real IAP, inventory/rewards/save changes, additional empty Bundles products, other tabs, Foundation packages and Blender.

## Ownership and architecture
Presentation: MainMenuView.Shop.cs. Editor authoring: MainMenuStarterBundleBuilder.cs. Existing project architecture, Commands, Models and Systems unchanged; read existing MenuModel eligibility. No domain state mutation or new Foundation API.

## State and persistence
No schema/version/migration. Only local scroll state and existing transient notice.

## UI, prefab, scene, and Inspector impact
- Direct prefab Assets/Prefabs/UI/MainMenuPage.prefab in existing MainMenu scene.
- Semantic host Content/Layers/Pages/SafeArea/PageContent/ShopContent, existing Canvas/sorting/Pages gate. No new modal, Replace/Stack or pause policy.
- Add ShopScroll/Viewport/Offers/StarterBundle and reparent original CoinOffers intact. Existing coin references and callbacks preserved.
- Direct Sprite dependencies Assets/Sprites/UI/MainMenu/Shop/StarterBundle/{Background,Coins,PriceButton,Inset,Fan,Arrows,Freeze,Magnet,InfiniteEnergy,Header,DiscountBadge}.png. Downloads originals unchanged; crop excess transparent Header margins. No Resources key or loader.
- New serialized shopScroll and starterBundleButton references. Menu view owns children/listeners until scene destruction; reopening reuses instances.
- Only Shop offer layout/hierarchy/new art is authorized. Preserve unrelated Inspector properties, fitting, captions, sprites and overrides. Back up prefab outside Assets. Validate source art and hosts before save; missing required art prevents save.

## Integrations and failure behavior
Works offline; no SDK/network/hot-update changes. Existing composed Pages/settings/loading gates apply. Missing bindings fail explicitly; scrolling clamps to content. No duplicated listeners on reopening.

## Performance considerations
Eleven direct Sprite assets; no runtime image processing/new Canvas/hierarchy scans/dependency lookup. Layout recalculates only on viewport changes.

## Acceptance criteria
- [x] Supplied art, labels, quantity, price and reference arrangement implemented.
- [x] Bundle precedes six coin offers; last product reachable above fixed navigation.
- [x] Pointer purchase preserves wallet; reopening reuses content; hidden/settings/loading gate callbacks.
- [x] Exact readback and screenshots at 720x1560 and 1080x1920 checked.
- [x] Protected UI retained; prefab/project validation and compilation pass.

## Verification matrix
| Boundary | Evidence required | Result |
| --- | --- | --- |
| Project conventions | validate_game_foundation_project.py | Passed, 0 warnings on 2026-11-20 |
| Unity compilation | No new compiler errors | Scripts compiled; final Console error query returned 0 |
| Focused tests | StarterBundlePlayModeTests and existing Shop tests | 3/3 passed; project EditMode assembly 53/53 passed |
| Runtime or asset behavior | Exact readback, portrait screenshots | All quantities/text/refs, 6 original offers and one Canvas confirmed; both target ratios visually reviewed |
| UI layers and authoring | Existing Canvas/gates; protected properties comparison | Protected original non-Transform component serialization unchanged; pointer/gates/reopen passed |
| Performance | Sprite size, lookup and listener review | 11 supplied Sprites, about 852 KiB on disk including meta; no per-frame lookup/image processing/new Canvas. No device memory claim |

## Definition of Done
- [x] Ownership matches implementation.
- [x] Acceptance and relevant failure behavior verified.
- [x] Save/SDK/hot-update/UI/Inspector impact handled.
- [x] Conventions, compile, focused tests and runtime checks pass.
- [x] Performance and remaining device checks reported.
- [x] Verified status requires evidence.

## Decision log
- 2026-11-20: User supplied complete layout, artwork and discount badge; retain existing purchase placeholder and original products.

## Verification evidence (2026-11-20)
- Red-first test job 7bc9c212cf8a42438b59917ce1398e02 failed on the missing ScrollRect before production changes.
- Shop regression job fe7bb3773d9d499294524a6b9895c3f2: 3/3 passed, including StarterBundlePlayModeTests.BundleAndAllCoinProductsAreReachableAboveNavigation, ShopCoinsPlayModeTests.OffersFitAndPointerFeedbackPreservesWalletAndInputGates and ShopHeaderPlayModeTests.ShopAwningClearsAnimatedWalletAndRestoresAuthoredPositions.
- EditMode job a81e97d78f864bb99364793a040b725e: 53/53 passed.
- Full project PlayMode job f3be7364203a4abe85d2ca0d10410edd completed 32 tests and reported two failures: ExtraStoragePlayModeTests.FifthLevelStillShowsTheExistingAdControls and ExtraStoragePlayModeTests.SixthLevelUnlocksEachExtraAndRestartRestoresTheButtons. Both fail the Locked Order raycast assertion (no hits) in Level05/Level06. Those scenes/scripts were outside this change and untouched. No before-change full-suite baseline was run, so these are not claimed as proven pre-existing. Full PlayMode suite is not green; no unrelated repair performed.
- Builder logged STARTER_BUNDLE_PROTECTED_COMPONENTS_UNCHANGED and STARTER_BUNDLE_BUILD_OK with Valid=True, Issues=0.
- Exact readback: one root Canvas; two offer sections; six original coin products; all quantity/price/duration/badge labels and new serialized refs correct.
- Screenshots: /private/tmp/clutter-shop-starter/Starter-720x1560.png, Starter-1080x1920.png, Coins-720x1560.png, Coins-1080x1920.png. Both initial portrait captures and scrolled coin region reviewed.
- Backup before edits: /private/tmp/clutter-shop-starter/backup/MainMenuPage.prefab and MainMenuView.Shop.cs.
- Changed boundary: MainMenuPage.prefab; MainMenuView.Shop.cs; new MainMenuStarterBundleBuilder.cs; new StarterBundlePlayModeTests.cs; existing ShopCoinsPlayModeTests.cs updated for scroll hierarchy; 11 new PNG Sprite assets and Unity-generated metadata; feature/UI adoption docs.
- No scene, Foundation package, other gameplay script, save schema, vendor SDK or Blender changes. Actual store checkout remains out of scope; button keeps the existing purchase-coming-soon notice. Device-specific Safe Area and memory profiling remain unperformed.


## 2026-11-20 Shop purchase popup supersession

The seven Shop purchase buttons (Starter Bundle and six coin offers) now open the shared no-internet popup instead of the former Purchases coming soon. notice. The earlier evidence above remains historical. Product art, quantities, prices and offer order are retained; controls outside Shop do not trigger this popup. See [shop-purchase-popup.md](shop-purchase-popup.md) for current behavior, lifecycle/gates, verification and remaining manual checks.
