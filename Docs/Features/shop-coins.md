---
id: shop-coins
title: SHOP coin purchase presentation
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-19
---

# SHOP coin purchase presentation

## Goal

Replace the existing SHOP empty shell with the supplied six coin offers in a three-column, two-row layout. Preserve the shared wallet, settings and smooth bottom navigation.

## User-visible behavior

- SHOP shows the supplied cyan banner with centered white outlined COINS in MikadoBlack.
- Six offers in reading order: 1000/$1.99, 5000/$8.99, 10000/$16.99, 25000/$34.99, 50000/$64.99, 100000/$99.99.
- Each card has a rounded gold rim, cream upper field, purple lower field and the supplied green price button. Coin images retain the provided artwork, with baked checkerboard exterior removed to real alpha.
- Quantity sits at the lower right of the coin field; prices remain on one line. All text uses MikadoBlack.
- Button tint supplies press feedback; a nonblocking Purchases coming soon. notice explicitly describes the current placeholder. Repeated presses restart the notice. No coin balance changes.
- Content fits both 720x1560 and 1080x1920 portrait ratios, below existing wallet and above the bottom navigation.

## Out of scope

Real IAP, product store connection, currency grants, shop awning art, changes to other tabs, wallet rules, settings, levels, save data, Foundation packages and Blender.

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| State mutation | None | Existing commands unchanged | This task changes no domain state |
| Observable/persistent state | Existing Model | MenuModel and WalletModel | Read only for input eligibility and verification |
| Shared rules | Existing System | Existing navigation/wallet | No changes |
| One-shot notification | Presentation | Existing MainMenuView.ShowNotice | Local display only, follows settings placeholder pattern |
| Unity presentation | ViewController | ViewControllers/Menu/MainMenuView.Shop.cs | Cached authored refs and one-time listeners |
| Editor assets | Editor | Editor/Menu/MainMenuShopBuilder.cs | Scoped prefab authoring through Unity APIs |
| Foundation | Existing UI contracts | No package edits | Single project QFramework architecture retained |

## State and persistence

No save schema/version or state mutation. Buttons only show a local presentation notice. No payment SDK, no external request, no currency grant.

## UI, prefab, scene, and Inspector impact

- Direct prefab: Assets/Prefabs/UI/MainMenuPage.prefab, instantiated by existing MainMenu scene. Only ShopContent and new SHOP serialized refs are owned by this feature.
- Sprite assets: Assets/Sprites/UI/MainMenu/Shop/{Header,PriceButton,Card,Coin1000,Coin5000,Coin10000,Coin25000,Coin50000,Coin100000}.png. MainMenuPage holds direct references, no Resources keys or duplicate popups.
- Host: Content/Layers/Pages/SafeArea/PageContent/ShopContent. Existing MainMenuView owns Canvas/sorting/Safe Area and five-page replacement. No modal or Stack/Replace changes.
- Existing Pages input gate composes Loading and SettingsOpen. SHOP callbacks also reject hidden tab/loading/settings states. Closing settings cannot release the loading gate.
- Cached listeners and authored children have menu-scene lifetime; tab reopen reuses the same content. No frame-by-frame scans or dependency resolution. A small shop layout refresh reacts only to safe-area size changes.
- Preserve all authored unrelated Image fitting, captions, sprites, offsets, scene overrides and controls. SHOP Heading may be replaced; other headings protected.
- Missing required imported source art fails the Editor build before prefab save. No runtime loading/failure state is introduced. Inspector confirmation is replaced by exact Editor readback and runtime checks.

## Integrations and failure behavior

Works offline. No IAP/SDK/network dependencies. Repeated tab changes do not clone content or add callbacks. Settings/loading disable presses. Scene destruction destroys the scene-local content/listeners. Source images are retained outside the project; cleaned alpha copies are generated non-destructively.

## Performance considerations

Nine direct Sprite dependencies. Coin images crop only fully removed exterior before import; max texture size 1024. No runtime texture processing. Layout updates only when viewport/safe-area geometry changes. No extra Canvas, material, popup, save write or polling loop.

## Acceptance criteria

- [x] Six correct quantities, prices and images, in 3x2 reading order.
- [x] Reference card/banner/button style and MikadoBlack; no visible baked checkerboard outside art.
- [x] Both portrait layouts fit, with unobstructed wallet/navigation.
- [x] Actual pointer presses show feedback without granting coins; reopen reuses same six buttons.
- [x] Settings/loading gates reject underlying SHOP presses and release correctly.
- [x] No unrelated prefab/scene/asset changes; compilation/convention/runtime checks pass.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Project conventions | validate_game_foundation_project.py | Passed, 0 warnings in isolated project |
| Unity compilation/prefab | Batch builder and validator | shop-build.log: COIN_SHOP_BUILD_OK; prefab Valid=True, no issues |
| Runtime | SHOP pointer, reopen, balance and gate checks | Final PlayMode full suite 25/25 passed; includes real pointer-down/up tint, click, balance, reopen and gates |
| Layout | Unity screenshots at both portrait ratios | SHOP-720x1560.png and SHOP-1080x1920.png rendered and inspected |
| Authoring | Guarded manifest, protected prefab property comparison | prefab-scope-audit.json: only existing ShopContent children and MainMenuView SHOP refs change; no existing documents removed |
| Performance | Cached refs/listeners/layout review | One-time binding, cached refs and change-driven layout; independent review found no material issue |

## Definition of Done

- [x] Ownership and final code agree.
- [x] All acceptance criteria have evidence.
- [x] Scope preserves authored unrelated UI and existing architecture.
- [x] Compilation, runtime and conventions pass.
- [x] Guarded backup/install and live editor validation pass.
- [x] Physical-device checks are reported as unverified.

## Decision log

2026-11-19: User supplied precise artwork/layout and requested continuing implementation. This bounded change fills the existing SHOP page. Clicks are presentation placeholders; billing remains out of scope. Project is not a Git repository; use fresh APFS clone, baseline hashes and guarded backup/install.

## Verification evidence

Evidence folder: /Users/zhangshuai/Documents/ChatGPT/Hunt/ShopCoinsUI. Isolated test project: /private/tmp/hunt-shop.jci55ws0/project.

- Initial red test failed specifically because SHOP had no coin cards; then all six real offers passed runtime verification.
- EditMode full regression: 53/53 passed, shop-edit-regression.xml. PlayMode initial full regression: 25/25 passed, shop-play-regression.xml.
- Independent read-only review found no material correctness/regression issue. The noted pointer-down/up evidence gap is addressed by the final test, which holds a press and checks the rendered Button tint.
- Source Header and PriceButton PNGs are byte-identical to supplied files. Coin processing removes only neutral exterior connected to canvas edges; white highlights enclosed by gold remain; all six were inspected on a cream composite. Card is native deterministic drawing based on the supplied reference, with no screenshot background or watermark.
- Final PlayMode regression: 25/25 passed, shop-play-final.xml; pressed tint tested after a held pointer-down. Live installation and validation completed below. No physical-device notch/touch rendering check has been performed.

## Installation and live verification

Installed 2026-11-19 into /Users/zhangshuai/Clutter Hunt with baseline-hash conflict guards and byte-for-byte post-copy checks: 30 changed/new files; no scenes, level artwork/data, save schema or Foundation packages changed. Prior contents and installation manifest are recoverable from /Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-金币商店接入前备份.zip.

Live Unity refreshed and compiled successfully after installation. Editor returned ready/idle, MainMenu remained active and console returned 0 error entries. Exact live prefab readback confirmed COINS, six bound buttons and each correct quantity/price/Sprite pair; prefab convention validator returned Valid=True, Issues=0. Live project convention validation passed with 0 warnings. Final test evidence (53 EditMode + 25 PlayMode, all passed) is saved under the evidence folder; both final screenshots are in the parent ShopCoinsUI folder. All changed runtime/scripts/assets match the tested isolated project. Physical-device notch/touch rendering remains a manual platform check; no real purchases or balance grants are implemented.


## 2026-11-20 Starter Bundle integration

The original CoinOffers and six product objects are retained intact under ShopScroll/Viewport/Offers, immediately after StarterBundle. The Shop now scrolls instead of shrinking all products to fit. The focused regression test follows the ScrollRect content and checks original products at the bottom scroll position. See shop-starter-bundle.md for current evidence and the separately recorded full-suite Level05/Level06 raycast failures.


## 2026-11-20 Shop purchase popup supersession

The seven Shop purchase buttons (Starter Bundle and six coin offers) now open the shared no-internet popup instead of the former Purchases coming soon. notice. The earlier evidence above remains historical. Product art, quantities, prices and offer order are retained; controls outside Shop do not trigger this popup. See [shop-purchase-popup.md](shop-purchase-popup.md) for current behavior, lifecycle/gates, verification and remaining manual checks.


## Coin-only Shop and freeze tool relock — 2026-11-27
User requests hiding Special Offers/Starter Bundle and Bundles/Small Bundle, leaving only existing coin products; relock the gameplay freeze icon. Keep both bundle roots and every asset/binding authored, but set the two roots inactive in MainMenuPage. Set CoinOffers anchored position to zero, keep its720×760size, and shorten Offers height to780(coin section plus20bottom padding). Preserve viewport, awning, wallet, six card quantities/prices, purchase popup, navigation and all other authored UI. Scoped idempotent native authoring method in MainMenuShopBuilder applies only these four fields. No new resources, state, persistence, payment behavior, Canvas or runtime searches.

All four gameplay tools now show the existing lock and disable interaction on levels1–7. Keep freeze ability code/assets developed, but reject activation from a locked button. Existing freeze ability test explicitly unlocks its isolated fixture; production is locked. Update obsolete visible-bundle expectations to verify hidden sections retain authored content and stay hidden on Shop reentry, and run coin purchase/gating and seven-level lock checks. UI layer ownership remains unchanged. Stop Play Mode after validation; preserve unrelated iOS and other changes.


Coin-only/relock verification completed:9distinct focused PlayMode cases passed. The four coin/hidden-bundle cases passed in `ceeda7fdfe794f26883587d280a7577c`; the final five affected lock/retained-ability/purchase-popup cases passed in `bca2225e9887416c80add9a9eb846ecd`. The first combined run also identified a real reset issue (the new locked freeze button was re-enabled on StartRound); binding now caches product availability and every thaw/reset restores that state. Actual seven-level pointer/replay checks and direct-event rejection pass. Existing ability regression explicitly unlocks only its test fixture and still verifies full freeze lifecycle.

Native prefab diff contains only four fields: inactive StarterBundle, inactive Bundles, CoinOffers position(-1026→0 onY), Offers height1806→780. Native authoring applied twice with identical serialized output. All six prices/quantities/Sprites, inactive bundle hierarchy/refs, wallet, viewport and navigation remain authored. Three portrait layouts720×1560/1080×1920/1170×2532pass; the final1170×2532coin-only screenshot was inspected. No new art/Resources/Canvas or per-frame lookup/allocation. Compile and final Console error checks are clean; project validation and diff check pass with the existing Request advisory. Play Mode stopped; no physical-device claim. [Evidence](Evidence/shop-coin-only/verification.json) and [Shop screenshot](Evidence/shop-coin-only/Shop-Coins-1170x2532.png).

## 2026-11-27 real SKU binding

The layout remains the six authored coin offers. Purchase behavior is now owned by [shop-iap.md](shop-iap.md): six exact consumable SKUs, store-localized prices when fetched, durable successful grants, and failure-only popup. Earlier no-IAP/no-grant acceptance describes the original art-only milestone and is superseded for runtime behavior.
