---
id: shop-iap
title: Shop coin SKU purchases
status: Verified
owner: Project
created: 2026-11-27
updated: 2026-11-28
---
# Shop coin SKU purchases

## Goal
Bind six existing coin buttons to actual store SKUs and show the existing purchase popup only on failure.

## User-visible behavior
Buttons purchase 1000/5000/10000/25000/50000/100000 consumable coins using com.room.diy.design.coins.<amount>. Purchases awaiting completion do not open the old popup. Successful purchases add the catalog quantity exactly once and persist before store confirmation. Store cancellation grants nothing and does not show a failure popup. Initialization, unavailable product and payment errors show the existing failure popup. Buttons reject duplicate purchases while one is pending. Existing hidden bundles stay hidden and do not initiate purchases. Keep authored prices as fallbacks, use store-localized prices when available.

## Out of scope
Real payment execution by the agent, publishing, account or credentials changes, App Store Connect editing, new promotional bundles, server receipt service, advertising/attribution, gameplay changes.

## Ownership and architecture
ShopPurchaseSystem owns purchase eligibility and transaction handling; Commands start, complete and dismiss; ShopPurchaseModel holds observable busy/failure state. Project Utility adapter wraps Unity IAP5.4.2 and an injectable interface; all callbacks route through Commands. WalletSystem atomically persists transaction ID together with coin balance; every existing wallet save retains the processed IDs. No Foundation changes. Register dependencies only in ClutterHuntApp.

## State and persistence
Optional transaction ID list extends the current wallet payload without resetting coins/energy. Append ID and coin grant in the same save before publishing to model and acknowledging the store. Duplicate callbacks across restarts do not grant twice. Failed save leaves transaction pending for redelivery. No settings/progression mutation.

## UI, prefab, scene, and Inspector impact
Existing six Button references and callback indices map to immutable catalog entries; no SKU text is drawn on product UI. MainMenuPage and existing ShopPurchasePopup prefab remain at their paths. Failure popup uses first-use Resources loading/cache, Popups/Replace and the existing modal gate. Purchase pending disables coin buttons only; callback owner survives scene changes. No new Canvas or purchase confirmation popup. Native Apple store presents payment UI. Editor never silently grants simulated coins; injected fake store used only by tests.

## Integrations and failure behavior
Unity IAP5.4.2 with services.core1.18.0. Install official unchanged tarballs when registry login-token expiry prevents normal installation. iOS StoreKit2 native store, consumable product catalog and app's existing bundle ID. No UGS authentication, analytics vendor or attribution dependency. Missing SDK/store products, offline/connect failure and errors map to failure; cancellation is distinct. Physical sandbox purchase and StoreKit product availability require the user's signed app/device and remain a device check.

## Performance considerations
Initialize store lazily on first Shop purchase; subscribe once at architecture lifetime; do not poll product lookup or resolve architecture dependencies per frame. No startup popup residency.

## Acceptance criteria
- [x] All six buttons issue the exact pictured SKU.
- [x] Processing/success/cancellation do not open the failure popup; failure does.
- [x] Busy rejects duplicate presses; failed or unknown transactions grant nothing.
- [x] Successful grants persist once and survive callback/restart duplicates; failed saves remain unconfirmed.
- [x] Existing wallet/energy/settings, popup gates and hidden bundle layout preserved.

## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Catalog and purchase flow | Fake-store EditMode/PlayMode | Passed locally; see evidence |
| Persistence and replay | Wallet save/duplicate/save-failure tests | Passed locally; see evidence |
| Native SDK | Installed package/version/compile | Passed locally; see evidence |
| Conventions | Project validator | Passed locally; see evidence |
| Actual App Store | Signed iOS sandbox purchase | Device check |

## Definition of Done
- [x] Local compilation/conventions and focused tests pass.
- [x] Exact SKU and popup trigger behavior verified.
- [x] Real device limitation stated; no claim of verified actual payment.

## Verification evidence (2026-11-27)

See [verification.json](Evidence/shop-iap/verification.json). Compilation and project conventions pass;182/182 EditMode tests pass. Runtime checks use injected stores for payments and actual gameplay gesture/pointer handlers. Signed-device sandbox payment and physical memory profiling remain manual checks; Verified describes the implemented and locally verified boundary.

## First-purchase partial-catalog correction — 2026-11-28

Unity IAP5.4.2 FetchProductsUseCase delivers success for available products followed by failure for unavailable definitions in the same fetch. The adapter currently maps every product-fetch failure to a whole-request failure. With a valid selected SKU this abandons the first purchase; a later restoration callback can mark the adapter ready, explaining why a second click succeeds.

Keep the selected request busy through partial failures affecting other SKUs and continue existing order recovery before payment. If the selected SKU is missing, or the catalog failure has no usable failed-product details, fail once through the existing failure popup. Preserve disconnect/restore/timeout failures, cancellation, transaction settlement and replay protection. No scene/prefab/Inspector/save changes, no SDK/package update, no real payment or upload. One lazy initialization and no new polling or background requests. Verification: reproduce the SDK product-failure callback against the original adapter, cover other-SKU/selected-SKU/whole-catalog and late callbacks, run EditMode suite and purchase UI PlayMode tests. Signed-device sandbox confirmation remains a device check.

## Follow-up local verification — 2026-11-28

[Shared verification](Evidence/release101-followup/verification.json). Final EditMode191/191; startup PlayMode5/5 including slow first frame, real Skip pointer, no-charge startup, Home return, failure/retry and teardown. The prior combined run passed10/10 covering Shop and locked tools across levels1/2/10, all-level lock state and freeze lifecycle. After adding Skip, Shop/tool cases again passed; the initial Skip fixture checked before Unity Start, corrected to await Start and the whole startup suite reran5/5. Native Release iOS arm64 compilation succeeded unsigned. Validator passed with the existing Request ownership advisory. Two portrait Skip screenshots inspected; no added Canvas. Startup prefab updated through Editor API; builder retains Skip; no Inspector task. Local verification does not establish physical iPhone cold launch or actual App Store sandbox behavior. No real payment, signed IPA or upload.
