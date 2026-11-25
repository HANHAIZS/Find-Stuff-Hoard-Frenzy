---
id: shop-small-bundle
title: Shop Bundles section and Small Bundle
status: Verified
owner: Project
created: 2026-11-25
updated: 2026-11-25
---

# Shop Bundles section and Small Bundle

## Goal

Add the user-supplied purple Bundles section and one Small Bundle card below Special Offers, above existing coin products.

## User-visible behavior

Purple banner reads Bundles. Cream/purple card shows supplied coin bag on upper left, lower-right2000label; to its right are two matching tan insets. Left inset has existing4tool icons in2×2grid, each×1as in the reference Starter Bundle. Right inset has supplied infinite-energy heart with1hcaption at lower right. Purple footer reads Small Bundle on left and supplied green$4.99button on right. All typography follows existing MikadoBlack white/outline style. Existing Starter Bundle and6coin offers retain art/prices/callbacks. Content scrolls vertically at readable fixed width, respecting fixed header/navigation. No duplicate empty cards are added.

## Out of scope

Real IAP/payment/receipt verification, reward granting, new inventory/energy schema, further bundle tiers, other tabs/scenes or unrelated UI changes. Button uses the existing purchase-message popup without spending/granting currency or energy.

## Ownership and architecture

MainMenuView.Shop owns binding, layout and callback. Editor MainMenuSmallBundleBuilder authors only the new subtree, coin section vertical offset and total scroll-content height through native Prefab APIs. Existing ShowShopPurchasePopup route and Commands/Model gates remain authoritative; no new domain types or Foundation changes.

## UI, prefab, scene, and Inspector impact

Existing direct prefab Assets/Prefabs/UI/MainMenuPage.prefab and MainMenu scene instance; Pages host Content/Layers/Pages/SafeArea/PageContent/ShopContent/ShopScroll/Viewport/Offers/Bundles. One serialized smallBundleButton reference. No new Canvas, popup, sort owner or Resources key. New direct Sprites Assets/Sprites/UI/MainMenu/Shop/Bundles/{Header,Background,Coins}.png copied byte-identical from selected originals. Inset/InfiniteEnergy/PriceButton SHA256matches existing sprites, reuse them plus existing4tool icons. Native import owns Sprite alpha/fitting; preserve original button Preserve Aspect/type elsewhere. Existing subtree serialized properties remain unchanged except Offers.height, Offers child list, CoinOffers.y and new view binding. Backup outside Assets and audit before/after. Missing required art/bindings prevents prefab save.

## State and persistence

No save/version/SDK/network dependency or model mutation. Purchase popup remains first-use Resources cached through existing owner. UI is reused on tab switches and destroyed with menu owner. Hidden/settings/loading/other modal input gates follow the existing purchase path.

## Performance considerations

Three new direct Sprite assets, remaining assets shared; no runtime asset scans, image generation, hierarchy rebuild or new Canvas. Preserve authored content height instead of resetting to1306on resize, so extra sections remain reachable. Refit on viewport size changes only.

## Acceptance criteria

- [x] Labels/art/counts/price/layout match the supplied arrangement and exact assets.
- [x] Starter Bundle, Small Bundle and all6coin offers are reachable and do not overlap fixed UI.
- [x] Real pointer opens existing popup, no wallet mutation; callback gates/reuse preserved.
- [x] Original prefab components/layout outside allowed scope unchanged, native validation passes.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Native art/prefab | Sprite paths, hashes, authored geometry/scope readback | Passed |
| Interaction | EventSystem pointer, callback gates/reopen, wallet invariance | Passed |
| Layout | Native portrait renders and bottom-most coin reachability | Passed |
| Regression | Existing Shop/Starter/purchase/header tests | Passed |
| Conventions/compile | Project validator and Console | Passed |
| Device | Physical handset/real IAP | Unverified/out of scope |

## Definition of Done

- [x] Assets imported natively, feature built and focused checks pass.
- [x] Scope audit, screenshots and remaining limits recorded.
- [x] Scoped Git commit preserves pre-existing iOS staged files.

Verified2026-11-25:all8Shop-related PlayMode tests passed, jobdf1d124d85a54ed5b0780e1f8b1bb5b7, including2new Small Bundle cases. Three portrait captures and initial Shop composition reviewed. Native Page validator0issues; protected component snapshot and exact3-blockscope audit passed. New3sourcePNG hashes match, remaining art shared. Test-only legacy free-coin assertions aligned with existing coin-plus Shop routing. Conventions pass with existing Request advisory; known framework teardown exception documented separately. No real payments/rewards, scene changes or additional Canvas. Physical-device and mobile profiling remain unverified. [Evidence and screenshots](../Evidence/shop-small-bundle/README.md).
