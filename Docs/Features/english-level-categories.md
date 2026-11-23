---
id: english-level-categories
title: Familiar English categories and two-second stash feedback
status: Verified
owner: Project
created: 2026-11-22
updated: 2026-11-22
---

# English categories and stash feedback

User request: replace every Chinese category name in Levels01–07 with idiomatic everyday English familiar to US/European women35+, using MikadoBlack and dark navy. When an item finishes entering storage, show its category in a pale-blue glossy frame above the actual tray for2unscaled seconds. Generate the frame to match existing tray art.

## Goal

Localize the seven levels’ object categories and make stash landings easy to recognize.

## User-visible behavior

Translate all76 distinct source labels, checking actual sprites for ambiguous labels: traffic toys include planes (Toy Vehicles), short cleaning tools are Dustpans, source water flasks are Water Bottles, plates/forks are Tableware, packaging bags include handled shopping bags. Use concise familiar nouns, standard US spelling, no slang/abbreviations. Existing English/custom test labels pass through. Unknown Chinese labels fall back to Items; actual source coverage is verified. Done replaces the completed-category placeholder. Other game notices and menus are outside this localization scope.

## Out of scope

No full-menu localization, gameplay rule changes, new rewards, changes to source item art, or Blender integration.

## Ownership and architecture

Translation is presentation-only: original encrypted levels, category IDs, item sprites, order targeting and persistence remain unchanged. A stateless Utilities/Levels catalog owns mappings; FirstLevelView caches category-to-English names when the definition is read. Existing interfaceFont is MikadoBlack; category typography explicitly retains that font, changes only category text to#123B78, and places compact-HUD names below the yellow rim and above the count badge (local center0,-25, size180x32). Long names fit within that area. Numeric badges and all unrelated authored UI remain intact.

A focused FirstLevelView partial owns a first-use cached prefab and reused toast instance; no second architecture, manager, state mutation or dependency lookup in callbacks. New prefab Assets/Resources/Prefabs/UI/Toasts/LevelCategoryToast.prefab (key Prefabs/UI/Toasts/LevelCategoryToast) directly references generated Sprite Assets/Sprites/UI/LevelStorage/CategoryToastPanel.png and existing Assets/Art/Fonts/MikadoBlack.otf. It mounts in existing Toasts, adds no Canvas and rejects all raycasts/interactions. It is instantiated on first stash landing. Each new landing replaces the displayed name and resets the2second deadline; order-destination and blocked/ignored taps do not show it. The notification also applies to the last full-tray landing and never gates the failure popup. Replay/owner disable clears it; scene destruction releases it. The compact tag is112–240design units wide (text-dependent) and52high, centered directly above the incoming item’s actual stash cell; it does not span the640unit tray. The cached item/tray/SafeArea transforms keep it12design units above the tray and preserve exact item alignment across portrait sizes, including viewport/safe-area changes. Missing prefab uses a noninteractive pale-blue fallback label while gameplay continues.

## Acceptance criteria

All authored categories display natural English in dark-blue MikadoBlack. Each stash landing displays one compact, text-sized pale-blue tag above the tray for two unscaled seconds; another landing updates the same instance. Orders do not trigger it. The tag never blocks gameplay or full-tray failure, and replay/disable clears it.

## Verification matrix

- All76 source labels covered with literal representative native-English expectations; original level byte hashes unchanged.
- Actual category labels in all seven scenes: no Chinese, MikadoBlack, dark navy and readable long-label fit at both portrait sizes.
- Real pointer stash pickup: no premature notification before landing, correct item category after landing, expiry at2unscaled seconds, refresh/reuse on consecutive drops, no order-pick notification or input interception, final-full-tray failure still functional.
- Restart/disable/scene lifecycle and missing-resource fallback; exact prefab bindings, alpha and no Canvas/raycast targets.
- Unity compile, focused and full regression, project conventions, representative visual captures, and fresh final code/language review. Device/GPU profiling remains unverified.

## Definition of Done

- [x] All source category coverage and runtime acceptance checks pass.
- [x] Native prefab/asset references and portrait visuals checked.
- [x] Full Unity regression, convention validation and fresh review complete.
- [x] Evidence stored, initial editor scene/play state restored.

## English glossary

| Source | English |
| --- | --- |
| 三明治 | Sandwiches |
| 上衣 | Tops |
| 乐器 | Instruments |
| 书刊 | Books |
| 书包 | Backpacks |
| 书籍 | Books |
| 交通玩具 | Toy Vehicles |
| 体育用品 | Sports Gear |
| 刷子 | Brushes |
| 包装袋 | Shopping Bags |
| 化妆品 | Makeup |
| 口罩 | Face Masks |
| 咖啡杯 | Coffee Cups |
| 啤酒瓶 | Beer Bottles |
| 围裙 | Aprons |
| 夹子 | Tongs |
| 宠物笼子 | Pet Cages |
| 帆布袋 | Tote Bags |
| 帽子 | Hats |
| 废纸 | Crumpled Paper |
| 彩球 | Balls |
| 手套 | Gloves |
| 手提包 | Handbags |
| 手机 | Phones |
| 扫把 | Brooms |
| 抱枕 | Cushions |
| 拖把 | Mops |
| 揉皱物 | Crumpled Paper |
| 插座 | Power Strips |
| 握力器 | Hand Grips |
| 易拉罐 | Drink Cans |
| 杂志 | Magazines |
| 杯具 | Drinkware |
| 果皮 | Fruit Peels |
| 梳子 | Combs |
| 毛巾 | Towels |
| 毛绒玩偶 | Stuffed Toys |
| 水壶 | Water Bottles |
| 水盆 | Basins |
| 烟灰缸 | Ashtrays |
| 照片 | Photos |
| 牛奶 | Milk |
| 猫砂 | Cat Litter |
| 猫粮 | Cat Food |
| 甜甜圈 | Donuts |
| 电子产品 | Electronics |
| 眼镜 | Glasses |
| 短柄清洁器 | Dustpans |
| 短裙 | Skirts |
| 短裤 | Shorts |
| 纸巾 | Tissues |
| 纸杯 | Paper Cups |
| 纸箱 | Boxes |
| 纸袋 | Paper Bags |
| 维修工具 | Tools |
| 罐头 | Canned Food |
| 背包 | Backpacks |
| 花瓶 | Vases |
| 花盆 | Plant Pots |
| 药瓶 | Medicine |
| 蛋糕盒 | Cake Boxes |
| 衣架 | Hangers |
| 衣物 | Clothes |
| 补剂瓶 | Supplements |
| 袜子 | Socks |
| 裙装与短裤 | Skirts & Shorts |
| 跳绳 | Jump Ropes |
| 逗猫棒 | Cat Wands |
| 钥匙 | Keys |
| 长柄拖把 | Mops |
| 长裤 | Pants |
| 零食 | Snacks |
| 零食袋 | Snack Bags |
| 面包 | Bread |
| 鞋子 | Shoes |
| 餐具 | Tableware |

User clarification: the tag is a small label for the incoming item category, not a large banner. The first long generated frame is discarded; the selected compact rounded frame uses a nine-slice Sprite so the small tag fits each name.

## Placement refinements —2026-11-22

User corrections: center the small tag directly above the incoming item in its actual stash cell, not the tray center. The tag follows that cached icon transform; edge-cell names shrink to fit inside the portrait without shifting the center away from the item. Move order basket category labels below the cream/yellow rim and above the numeric badge (center y-25, height32); keep MikadoBlack/navy. Owner disable/replay invalidates in-flight feedback so disable→reenable cannot resurrect a pending name.

Edge-fit implementation detail: the real Safe Area can be wider than the fixed720unit Toasts host under CanvasScaler Expand. Compute available left/right space from the cached Safe Area world corners in toast-host coordinates. Use font18–24 for the compact tag; do not shift its center away from the item.

## Final evidence —2026-11-22

- Final full PlayMode83/83 passed (222.82s); full EditMode96/96 passed (3.01s). Final focused runtime4/4 passed after the item-alignment/header-position/SafeArea corrections. Red-phase snapshots prove the absent translation, early lifecycle and wrong-position checks fail before their changes.
- Seven scenes at720x1560 and1080x1920: category font/color and complete long-name geometry; edge slots1/4/7 remain directly item-aligned and inside the screen. Actual pointer landings, repeated/reset timing, timeScale0 expiry, order exclusion, replay, disable→reenable, missing prefab fallback and seven real pickups through final full-tray failure covered.
- Native prefab readback: inactive root, no Canvas or raycast targets; noninteractive CanvasGroup; MikadoBlack; nine-slice direct Sprite. Generated PNG2061x763 with alpha, native Sprite rect(0,59,2061,649), border180 each side, PPU multiplier12.48077. Source PNG pixels preserved; no original tray/item/level bytes rewritten. Encrypted byte hashes unchanged; their modification dates precede this task.
- Original Level03 editor scene and Play Mode restored; QA/tests used MemorySaveStore. Final compiler/console check has zero errors; convention validation passes with zero warnings. Fresh independent code/language review has no remaining Critical/Important findings.
- Evidence directory: `Docs/Features/Evidence/english-level-categories`. `full-editmode.json`, `full-playmode.json`, `focused-playmode.json`, `prefab-verification.txt`, `review.md`, source hashes and final screenshots provide verification. `english-map.json`/`source-categories.json` pair translations with original categories/art IDs.
- Final art: `Assets/Sprites/UI/LevelStorage/CategoryToastPanel.png`, generated using the built-in image_gen tool. Exact selected prompt, style reference, source output and discarded long-banner rationale: `image-provenance.json`. Consuming prefab: `Assets/Resources/Prefabs/UI/Toasts/LevelCategoryToast.prefab`.
- Code ownership: `LevelCategoryNames` is a stateless utility; `FirstLevelView.CategoryFeedback` owns level presentation/cache and lifetime; `LevelCategoryToastView` renders one transient tag; `LevelCategoryToastBuilder` performs native Editor authoring. Existing Room/StorageHud/Settings partials contain only the necessary hooks/position change. No business-model/save/command changes.
- Performance: one first-use Resources load/instance, reused labels, cached scene transforms, no lookups or allocations in active per-frame positioning. UI geometry changes only when width changes. No Inspector work remains for these seven scenes. Mobile device/GPU profiling was outside this desktop UI verification.
