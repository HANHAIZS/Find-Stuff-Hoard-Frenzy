---
id: shop-awning-wallet-motion
title: Shop awning and wallet transition
status: Verified
owner: Project
created: 2026-11-19
updated: 2026-11-26
---

# Shop awning and wallet transition

## Goal

Add the user-supplied blue striped awning to SHOP with centered Shop title, and animate the shared currency groups apart when entering SHOP so they do not cover the title. Follow the supplied video pattern of center-to-sides movement and smooth return.

## User-visible behavior

SHOP shows full-width awning at the top, Shop in white MikadoBlack with dark blue outline at the center. Coins and energy keep current order and natural appearance, smoothly move to left/right sides for SHOP and return to authored positions on other pages. Retarget quickly without snapping. Title appears synchronously with the Shop page; coins move outward more slowly on entry while keeping the existing return cadence. Six existing COINS offers retain quantities/prices/buttons and geometry. Settings remains HOME-only.

## Out of scope

Special offers/bundles pictured in the layout reference, IAP, new wallet rules, currency reorder, other-page layout redesign, saves or settings changes.

## Ownership and architecture

| Responsibility | Owner | Path | Notes |
| --- | --- | --- | --- |
| Unity presentation | ViewController | MainMenuView.ShopHeader.cs | Cached transforms, viewport geometry and damped motion |
| Asset authoring | Editor | MainMenuShopHeaderBuilder.cs | Scoped prefab edit and one new Sprite import |
| State mutation/model/system | Existing project roles | Unchanged | UI motion is presentation only |
| Event/Utility/Foundation | None | Unchanged | No new dependencies |

## State and persistence

Existing MenuModel selected tab drives animation; no new business state, commands, schema/version/migrations. Wallet subscriptions/value changes unchanged.

## UI, prefab, scene, and Inspector impact

Direct prefab Assets/Prefabs/UI/MainMenuPage.prefab keeps one Canvas, seven layer hosts and existing gates. New ShopAwning Image is under Pages/Background; header decorative only and extends top notch. Existing ShopContent/Heading becomes the centered title at safe top y=-132, rect220x90, font64 with blue outline; host gets CanvasGroup for visibility without raycasts. Other-page headings/properties protected. Existing wallet currency transforms are direct serialized references, caching authored endpoints before animation; no runtime hierarchy scans or recapture during animation. Safe width determines side destinations. Only Shop chrome, focused bind/render/update/layout hooks and rebuild hook may change; other authored fields/sprites/control geometry preserved.

New Sprite: Assets/Sprites/UI/MainMenu/Shop/Awning.png, exact copy of supplied 商城界面之顶部栏.png, direct reference owned by MainMenuPage. Imported Sprite Single, alpha, no mipmaps, no compression, max2048. No Resources keys/loaders or new popup/Canvas/material. Scene-owned children and cached refs die with menu; repeat visits reuse. Existing settings Replace first-use popup and loading/Pages gates unchanged. Decoration does not raycast; moving buttons retain existing commands and gates.

## Integrations and failure behavior

Offline; no SDK/consent/hot-update or network. Missing header/wallet refs fail binding explicitly; builder validates required assets/hosts before saving. Scene teardown stops animation with owner. Fast reverse preserves current blend/velocity. Viewport changes reapply from cached authored endpoints at current blend. Existing callback eligibility remains.

## Performance considerations

One Sprite, cached refs, one damped scalar while moving, constant transform updates only during motion or viewport changes. No per-frame searches/subscriptions/dependency resolution/texture processing. Standard Text/Outline/CanvasGroup.

## Acceptance criteria

- [x] Supplied awning and centered Shop title match reference while existing coin cards remain.
- [x] Currency groups move continuously apart to clear the title, title appears with the Shop page, fast reversals do not snap and leaving SHOP restores original endpoints.
- [x] Both portrait viewports fit wallet/art/title and preserve actual wallet/card pointer input.
- [x] HOME-only settings and modal/loading gates retained; reentry reuses art/content.
- [x] Compile, full regressions, conventions, asset readback/scope audit and guarded install pass.

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Runtime | Pointer tabs, continuous motion/reverse/restoration, currency/card input | Passed; evidence below |
| Layout | 720x1560 and1080x1920 screenshots, nonoverlap bounds | Passed; evidence below |
| Regression | Full PlayMode/EditMode | Passed; evidence below |
| Assets/conventions | Scoped Unity builder/readback and Python validator | Passed; evidence below |
| Lifecycle/performance/scope | Cached ref review, document/hash audit, backup/install | Passed; evidence below |

## Definition of Done

- [x] Scope and roles match implementation.
- [x] Acceptance criteria verified with evidence.
- [x] Compile, regressions and conventions pass.
- [x] Guarded install and live checks complete.
- [x] Physical-device rendering remains explicitly unverified.

## Decision log

2026-11-19: Bounded change to existing SHOP/menu flow. Video inspected with timestamped frames: HOME currency groups centered; Journey page separates them horizontally to clear center title. Apply this transition to SHOP and restore on other tabs, preserving current coin/energy order. Reference promotional products are not requested as new features; existing six coin cards stay.

## Verification evidence

Initial focused test failed because currencies did not move on SHOP entry. Full final PlayMode regression passed31/31, covering smooth outward movement, rapid reversal without snap, returned authored endpoints across all four other tabs, wallet pointer add, HOME-only settings/modal gates and same-instance reentry at720x1560 and1080x1920. The viewport fixture explicitly returns HOME before measuring initial endpoints; the first run revealed second-viewport state remained SHOP, corrected only in test setup. Both final Shop-Awning screenshots were inspected. Full EditMode passed53/53. Scoped prefab audit changes six existing documents: Shop heading transform/component list/Text/Outline, Background children and MainMenuView new refs. No original documents removed; wallet authored transforms, cards and other pages byte-identical. Awning PNG byte-identical to supplied image. Independent read-only review found no material findings. Cached transforms, one damped scalar during motion and viewport-only layout updates introduce no searches or subscriptions. Evidence directory: /Users/zhangshuai/Documents/ChatGPT/Hunt/ShopHeaderUI/evidence. Physical-device rendering remains unverified.

## Installation and live checks

Installed14 files with baseline conflict guards and exact-byte verification. Backup: /Users/zhangshuai/Documents/ChatGPT/Hunt/ClutterHunt-Shop棚檐和钱包动画接入前备份.zip. Live Unity refreshed/compiled; readback confirmed Awning Sprite path,234-unit header, Shop/MikadoBlack title at(0,-132), cached currency refs retaining authored positions(-114,0)/(114,0). UiPrefabValidator returned Valid=True/Issues=0. Error console returned0 entries; live project validator0 warnings. Installed files hash-match tested source/assets. Full regression53 EditMode and31 PlayMode passed. No scene, save, level-data or Foundation edits; existing six offers and other-page authored properties preserved. Isolated runtime screenshots use the exact installed sources; physical-device rendering unverified.

## Synchronous title and slower Shop entry (2026-11-23)

User requests Shop title to appear in the same tab-switch frame as the Shop page, with slower leftward coin-panel avoidance. Remove the title's wallet-blend delay; set heading alpha from page selection immediately in RetargetShopHeader. Enter-Shop SmoothDamp time0.06→0.12s, preserving the current0.06sreturn motion, responsive endpoints, continuous reversal and all currency behavior. No scene/prefab/art changes or new animation owner.

Verified2026-11-23: existing header regression first failed with heading alpha0in the tab-switch frame (job62866a953e1c40eea085c54b067537c5). Final3/3focused PlayMode tests passed (jobf552e05b2dba467ab0d5d02efd4016f5,17.95s): header geometry/motion/reversal and same-frame title from HOME/Rank/Team/Levels at both portrait sizes; wallet persistence/input; Shop purchase modal/menu restoration. Compile check0errors; project validator passed with its existing nested Request ownership warning; diff check passed. Runtime change limited to MainMenuView.ShopHeader.cs: synchronous selection-owned title alpha,0.12sShop-entry damping and unchanged0.06sreturn. Authored endpoints, asset references, page/wallet rules and prefab/scene files unchanged; no new runtime lookup/allocation or device sweep.


## Shop title reference shadow (2026-11-26)

Only change ShopContent/Heading/Title text effects. Preserve MikadoBlack64, white100%opacity, position/size/scale and heading transition. Reference660-wide data uses #041D6D, hard shadow X2/Y0.5down, blur0, spread0.5. Map to720 design units: right2.181818/down0.545455. Use existing outline with additional0.545455edge radius for the slight spread, same blue, plus a separate hard Shadow. No runtime script, hierarchy/layout or other caption change. Scoped native prefab authoring and shared full builder use one helper. Check exact native effects/diff, compile, existing Shop header transitions and capture at720x1560/1080x1920, project conventions. No device claim.

Verified 2026-11-26: native prefab diff contains only Shop Title outline color/distance/alpha mode and added Shadow. Text/font64/geometry and all unrelated controls remain unchanged. Exact native shadow(2.1818182,-.54545456), color#041D6D; outline4.5454545. ShopHeaderPlayModeTests passed1/1 across720x1560and1080x1920 (job `14a39e8b46d3404e9f577e425cd71aeb`); native720capture visually reviewed. Native prefab convention0issues, compiler/console0errors; foundation passes with existing ownership advisory. Native serializer introduces standard trailing spaces in two empty fields, preserved per native-authoring rule; source/docs diff check clean. No runtime component/custom mesh work; standard Shadow mesh expansion applies only when the title rebuilds. [Evidence](../Evidence/shop-title-shadow/verification.json).


### Rounded single-edge correction (2026-11-26)

Latest close-up supersedes the previous offset-shadow treatment. Existing Outline plus Shadow copies the outline a second time, while the four diagonal Outline samples leave stepped corners. Replace both Shop Title effects with one rounded circular mesh outline: #041D6D,6design-unit symmetric radius,24angular samples, no directional offset. Keep original white glyphs/font/position/size and transitions. A focused presentation mesh effect under ViewControllers/Menu rebuilds only when the Text mesh changes, reusing buffers; no Update or per-frame scans. Native scoped authoring removes legacy effects only on this title; full header builder shares the same styling helper. Test one effect owner, symmetric visible stroke, no old shadow, then inspect native Shop captures and run the existing header/transition test.

Verified correction: new regression first detected2edge mesh modifiers (job `c5c738f1798a43e785e28b66d441ff3b`). After native replacement, both Shop header PlayMode cases pass2/2 (job `58cca54fd69b45698708ef7ef6c90bc2`), proving one stroke owner, no legacy shadow, equal6unit expansion on all four sides, preserved transitions/wallet clearance and720/1080captures. Actual720Shop image reviewed: smooth navy outer contour without duplicate ledges. Native prefab validator0issues and Console0errors. Only title effect components changed in prefab; native text geometry retained. Reused mesh buffers/24offsets, no per-frame callback; four-glyph title approximately600vertices. Earlier offset-shadow treatment is superseded. [Evidence](../Evidence/shop-title-rounded-edge/verification.json).
