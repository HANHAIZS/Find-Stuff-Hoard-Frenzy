---
id: first-level
title: Courtyard Cleanup
status: Verified
owner: Project
created: 2026-11-12
updated: 2026-11-23
---

# Courtyard Cleanup — 庭院聚会后

## Goal

在 Unity 中离线游玩已批准的露天庭院第一关，34 个独立可点击物品；四个球，其余五类各六件订单，沿用后续关卡的手绘美术和共享收纳流程。

## User-visible behavior

- 竖屏进入庭院，顶部三张当前订单为 Paper Cups、Hats、Balls，各4件；随后补入 Drink Cans、Snack Bags、Cushions。全部三个箱和七个暂存格开放，沿用现有五按钮底部栏。
- 点击最上层可拾取的物品。物品被上层轮廓遮挡时提示先移开遮挡物。命中当前订单直接入箱，否则入暂存。
- 订单完成后补入下一订单，并自动匹配暂存物品。暂存满且无法继续匹配时失败。完成全部订单时通关。
- 结算界面可以重玩。关卡数据损坏时显示加载错误。

## Out of scope

其他关卡、服务器、真实广告、跨会话存档、商业化和分析上报。

## Ownership and architecture

| Responsibility | Owner |
| --- | --- |
| 关卡输入和状态推进 | QFramework Commands |
| 本局订单、物品和暂存槽 | LevelModel |
| 归类、遮挡、胜负 | LevelSystem |
| 加密配置读取和图形判定 | 项目 Utility |
| 竖屏画面、输入和反馈 | FirstLevelView |

## State and persistence

本局状态驻留内存。加密配置为二进制 TextAsset。AES-256-CBC 使用随机 IV，HMAC-SHA-256 覆盖信封头、IV 和密文。先验签，再解密，再解析。离线客户端包含密钥，目的为防止明文暴露和检测意外损坏。

## UI, prefab, scene, and Inspector impact

- Assets/Scenes/Level01.unity 为首关入口。Assets/Levels/Level01.bytes 和 Assets/Sprites/Level01 美术由场景显式引用。
- 720 × 1560 居中适配安全区。单个 Canvas 以固定子层顺序管理七个语义宿主。结算和重试确认共用一个按需创建并复用的模态，采用 Replace。模态激活时锁住页面和面板输入。纯展示图形和提示不拦截射线。
- 层与视图实例生命周期随关卡场景。游戏逻辑由命令驱动，不依赖广告、资源热更或联网。

## Acceptance criteria

- [x] 配置在项目中以认证密文存储，篡改拒绝。
- [x] 24 个独立摆放、六类各4件及三组初始目标正确加载。
- [x] 正确收集、暂存回流、遮挡、失败和重试均有验收，存在完整通关路径。
- [x] 编辑器 Play Mode 渲染关卡，前台指针事件可触发通关和重玩。

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| Project conventions | 静态校验 | 通过，0 个警告 |
| Unity compilation | 编辑器编译 | Unity 2022.3.62f3c1 编译成功 |
| Focused tests | EditMode 对密文和玩法进行测试 | 4 项通过，覆盖认证篡改拒绝、遮挡、暂存回流、满槽与重试 |
| Runtime or asset behavior | 首关实景和状态读回 | 前台 Play Mode 逐件触发 25 次指针事件，胜利弹窗正常，重玩恢复完整棋盘 |

## Definition of Done

- [x] 编译、静态检查与首关验收完成。

## 历史书房版本记录

以下记录保留旧版本的迭代过程；当前庭院内容以文件末尾 Approved courtyard redesign 与其最新验收为准。

## Verification notes

Game View 失焦时，测试探针因 Editor 屏幕尺寸和帧暂停而未完成。将 Game View 切到前台后，通过 EventSystem 的射线检测和点击回调走完首关。触屏真机验证留待目标平台确定后进行。

## 布局改版

使用 720 × 1560 的书房背景。现有场景通过 Inspector 直接引用 `Assets/Sprites/Level01/Study.jpg` 和 `Assets/Levels/Level01.bytes`。背景与物品在关卡初始化时由现有视图创建，随场景销毁。

25 个摆放分布在右墙搁板、桌面和椅子与地毯。桌面杂志分为两堆，第一轮至少有两本杂志和两张照片可直接拾取。沿用现有实例顺序、缩放、点击轮廓、25 个实例和五张订单。编辑过程只在内存处理明文数据，继续使用原有认证加密信封。

### 改版验收

- [x] Unity 导入的背景为 720 × 1560，25 个物品实例的位置和旋转与新配置逐件一致。
- [x] 开局可直接拾取两本杂志和三张照片。使用 Play Mode 指针事件处理器走完 25 件物品并验证胜利状态、结果弹窗和重玩。
- [x] 静态项目检查通过，零警告。4 项首关 EditMode 测试通过，包含遮挡及密文篡改检测。

改版验证覆盖 1080 × 1920 Game View 渲染和场景内逐件 Transform 读回。通关探针向运行中的视图发送指针事件以验证拾取、全部订单和重玩，跳过逐帧动画等待。峰值暂存占用为 0。真机触控与动画时序未作专项验收。

## 背景自适应与物品落点

同一张书房图保留中央 720 × 1560 构图，并恢复原图两侧画幅。背景作为 Canvas 的全屏装饰层，按棋盘的位置和缩放映射原图，侧边露出连续场景。超出原画边界时延伸画面边缘。背景不拦截输入；棋盘与 HUD 仍在安全区内等比布局。

调整相框、桌沿纸品和零食等物品的摆放坐标，使接触位置贴合搁板、桌面或椅子周边。使用同一批 PNG、尺寸与点击轮廓。更新数据仍写入认证加密信封。

- [x] 三种竖屏比例下，背景铺满 Canvas，家具与棋盘坐标一致。
- [x] Unity 载入 25 个物品，开局至少两本杂志和两张照片可拾取，通关及重玩可用。
- [x] 首关 EditMode 测试与项目校验通过。

- Unity 2022.3 Game View 在 1080 × 1920 验证满屏背景和 25 个物品坐标。适配回归测试覆盖 720 × 1560、1080 × 1920 与 1080 × 2520。七项 EditMode 测试及 Foundation 项目校验通过。
- Play Mode 通过视图指针处理器走完全部 25 件并重玩，测试跳过拾取动画等待。移动端真机仍未验证。

### 两处悬空修正

将零食袋移到右侧桌面，将白色衣物移到椅面靠内的位置。仅调整两个实例的坐标。

## 英式乔治亚书房背景

- 背景改成带格窗、石质窗台、护墙板和灰蓝色木作的英式乔治亚住宅书房。使用柔和均匀照明，降低背景细节和对比度，突出前景物品。
- 保持 `Assets/Sprites/Level01/Study.jpg` 的 1033 × 1560 画幅以及原有场景引用，沿用现有运行时背景投影。
- 保留 `Assets/Levels/Level01.bytes` 中的 25 个摆放记录、24 种物品、顺序、角度、尺寸和轮廓。桌面、搁板、椅背和椅面按这些摆放对应的支撑位置设计。
- 通过当前关卡数据叠放实际 PNG，检查相框与搁板、纸品与桌沿、衣物与椅面，并运行项目规范检查。Unity 2022.3.62f3c1 在临时项目副本完成导入，确认场景仍绑定原 Sprite，导入尺寸为 1033 × 1560。项目规范校验通过。
- 校验和确认场景文件、背景导入设置、关卡密文及 24 张物品 PNG 未变。叠放预览已核对全部 25 个物品实例。当前打开的 Unity 编辑器 MCP 会话断开，本次未在该窗口复核 Play Mode。

## 首关点击拾取动效

- 第一关复用第二至第四关的拾取流程。匹配订单时物品先上抬放大并显示绿勾，再弧线飞入箱口。箱子在落地后跃动，计数更新。收满时短暂显示完成绿勾，再补单或结算。
- 暂存物品上抬后飞入暂存格，格内图标在落地后显示。第一关继续使用自己的单屏交互配置。
- FirstLevelView 管理 Effects 临时精灵、订单箱反馈和动画期间的输入门控。飞行仍使用同一 Canvas 下的 Effects 相对坐标；重玩复位箱体，实例随场景销毁。拾取和订单推进仍由 QFramework 命令处理。
- Play Mode 从真实第一关入口验证暂存、入箱、补单与重玩，检查单屏拖动和动效结束时的计数、图标与临时节点。运行编辑模式现有用例和 Foundation 项目检查。

Unity 验证副本从第一关场景执行指针拾取，确认原地上抬放大、绿勾、计数、落箱跃动、暂存图标、收满和重玩，并检查单屏拖动配置。1 项 Play Mode 和 19 项 EditMode 测试通过。真机触控待复测。

## Approved courtyard redesign — 2026-11-23

User approved the warm hand-drawn HOME courtyard background and24-item placement concept and authorized actual Unity import. Replace the current Level01 background/board configuration; preserve its scene identity, level number, current HUD/navigation, first-level single-screen input, shared pickup/refund/coins/victory/next-level rules and production save.

Background: Assets/Sprites/Level01/Courtyard.png (approved background-only image, no baked HUD or collectible art). Scene FirstLevelView.study directly references its Sprite. Independent collectible Sprite references reuse finished later-level assets by original resource ID wherever available. New missing cushion artwork, if generated, belongs in Assets/Sprites/Level01/CourtyardItems. Six categories with4items each: Paper Cups59, Hats11, Balls236 (opening orders), Drink Cans5, Snack Bags4, Cushions200.24 placements, authenticated encrypted Assets/Levels/Level01.bytes, alpha-derived shapes from final PNGs. Keep old study/old items for recovery rather than deleting them.

A project Editor tool authors the configuration and updates only the existing FirstLevelView fields through Unity SerializedObject/scene APIs. No text edits of scenes/prefabs/assets; no Foundation changes or new runtime components. Native builder keeps identifiers, source paths, dimensions and relative background coordinates reproducible. Readable PNG processing is temporary in-memory and does not change shared Sprite import settings. Scene destruction owns background/items; no new Resources keys or startup loads.

Acceptance: actual Unity Level01 shows approved courtyard with24separately clickable items, six4-item orders, correct opening English labels/Mikado navy, seven-cell tray and existing five-button footer. Items sit on the bench/table/steps/paving with recognisable silhouettes, minimal overlap, no UI occlusion or floating props; no horizontal pan required. Verify encrypted authentication, exact scene bindings/counts/targets and outline validity; actual pickup to current basket and stash/category hint; deferred order refills and stash return; full24item win, two-stage victory, replay restores24, Continue reaches Level02; target portrait/Simulator screenshots and shared regressions. Confirm later-level scenes/configs/source PNGs unchanged against hashes. Native screenshot is final visual evidence, not generated mockup.

### Courtyard final acceptance

- [x] Actual Level01 native scene uses Courtyard.png plus24independent item Sprite references,24alpha shapes and6orders×4. Opening Paper Cups/Hats/Balls; no flattened mockup used at runtime.
- [x]23finished later-level original-IDSprites reused unchanged; one transparent yellow cushion added. Shared original PNGs and Level02–07scene/config hashes unchanged across574protected files; Level01GUID unchanged.
- [x] Real-pointer integration completed24pickups, temporary storage/refill return, victory, Continue→Level02 with one energy charge and replay restoration. New content and visibility tests observed failing before implementation/refinement, then passed.
- [x]91/91PlayMode and96/96EditMode tests passed on final content; convention validation0warnings, compile/console0errors. Portrait test baseline corrected a free-aspect pan-assumption failure without modifying gameplay or weakening assertions.
- [x]12iPhone12/13/14Simulator profiles: all24shape bounds inside viewport and between live order/tray HUD, original backdrop mapping, footer white-rim alignment and bottom paint passed. Native screenshots reviewed; physical-device certification is not claimed.
- [x] Dirty-scene guard and test-resolution cleanup reviewed and verified. Restored Level01/iPhone13ProMax/Play with original FileSaveStore; no further Inspector setup required.

[Native screenshots, reports, review and asset-generation provenance](Evidence/first-level/courtyard-import/README.md). Performance: no new runtime components, lookups or per-frame logic;24items replace25, with a new background and one additional cushion texture. Old study and original item resources retained for recoverability.

## Shared correct-pickup pacing (2026-11-23)

User requests less hesitation and faster flight for items matching a current basket; wrong-category travel to the stash must retain its existing cadence. Shared FirstLevelView.Room animation applies to all seven levels. Correct lift0.14→0.05seconds, flight distance/3400clamped0.12–0.28seconds (was distance/2300clamped0.20–0.44), completed-order check hold0.22→0.10seconds. Preserve stash lift0.14, speed2300and0.20–0.44bounds exactly; retain paths, shrink/rotation, landing, input serialization, category feedback, orders and persistence. No scene/art/prefab changes.

Verified:5/5focused PlayMode tests passed (jobc5ac026649764a789dbd95c6a9974107,36.79s): complete24-item courtyard playthrough with stash/refill/win/replay/Continue; real stash landings/category lifetime and nonblocking input; disable during flight; fallback/full tray; animated baskets across all7levels and replay. Source review confirms stash lift, distance divisor, min/max duration, curve, shrink/rotation and landing callbacks unchanged. Unity compile reported0errors; project validator passed with its preexisting nested Request heuristic warning; diff check passed. Only FirstLevelView.Room.cs runtime values changed; no extra resources, allocations, assets or Inspector changes. A trial wall-clock micro-timing assertion passed on old code under variable render frame times and was discarded rather than retained as false coverage; existing real-interaction tests cover the relevant behavior. No device sweep or Player build needed for this local cadence tuning.

## Blocked-item shake feedback (2026-11-23)

On a real board click returning PickupStatus.Covered, shake that existing item horizontally in place for0.24unscaled seconds with6design-unit amplitude and decaying oscillation. Keep its original depth/rotation/scale and existing English notice. The item remains on the board; no stash/order/progress/energy changes and no global busy gate. Repeated blocked clicks restart from the canonical position, canceling the previous shake. Restore position on accepted pickup, replay, view disable/destruction and normal completion. Shared view applies to all seven levels. No art, scenes, prefabs, hardware haptics or extra resources.

Verified: real-pointer blocked-item regression first failed with0movement (job76b230bb03bc4e13a56bf2c2e5c42501). After implementation,6/6focused PlayMode tests passed (job2301b7221f004bfdabe893ab620fe8ab,38.65s). New regression covers visible motion at timeScale0, repeated clicks, exact position restoration, unchanged remaining/stash/order counts, no busy gate, disable and replay cleanup. Existing actual pickup/category/full-tray, courtyard full playthrough and seven-level basket/replay checks remain green. Compile0errors; project validator passed with the existing nested Request heuristic warning; diff check passed. Changes:FirstLevelView.Room.cs owns one bounded coroutine/target reference, FirstLevelView.cs routes Covered and cancels before accepted collection/replay, FirstLevelView.Settings.cs cancels on disable. No assets, serialized references, new Resources loads or recurring dependency lookup. No device sweep or Player rebuild required for this scene-owned visual feedback.

## Compact layered courtyard —2026-11-25

Current content supersedes the historical24-item revision: approved compact background,34independent props, explicit seat/table/lid/paving support, whole-brim floor/bench hat checks and17initially blocked props. See [current spec](first-level-layered-courtyard.md) and [native evidence](../Evidence/first-level-layered-courtyard/README.md). Four-ball guide, shared HUD/game rules and level2–7 remain intact.
