---
id: seventh-level
title: 宠物区
status: Verified
owner: Project
created: 2026-11-17
updated: 2026-11-17
---

# 宠物区

## Goal

以 APK 第 22 关的宠物区数据新增项目第 7 关。使用确认的美式新英格兰乡村背景，完全保留 170 个摆放和 34 个订单。

## User-visible behavior

第 6 关胜利弹窗进入宠物区。玩家可以左右移动查看房间、拾取物件、临时存放并完成订单。沿用第 6 关的附加槽点击解锁和本局重玩复位。

## Out of scope

改动现有关卡摆位、订单或素材，修改运行时代码、SDK、广告、存档和 Foundation 包。

## Ownership and architecture

- `Assets/Scenes/Level07.unity` 直接引用 `Assets/Levels/Level07.bytes`、`Assets/Sprites/Level07/PetCorner.png` 和 104 个物件 Sprite，其中 53 张在 `Assets/Sprites/Level07/Items`，51 张直接引用第 3–6 关已验收的同源 Sprite。资源随场景视图加载和释放。
- 摆放、订单和点击多边形保存于现有认证密文格式。新形状来自最终 PNG，复用形状来自该 Sprite 的已有项目配置。保留透明空洞和独立部件。
- 关卡内沿用 FirstLevelView、QFramework 的 StartLevelCommand、PickLevelItemCommand、LevelModel、LevelSystem，以及既有 Pages、Effects、Toasts、Popups、Blockers 的排序和门控。无新运行时类。只在 Level06 配置胜利目标，之后追加 Level07 构建条目。

## State and persistence

沿用现有本局状态和重置路径，无新增持久化状态。

## UI, prefab, scene, and Inspector impact

使用已有 HUD 布局、背景横移和安全区。保留已有图集设置、共享资产、Prefab 和其他场景引用。新增 Level07 场景中的背景、加密关卡和物件绑定。

## Integrations and failure behavior

资产或密文读取失败沿用现有提示。写入前备份第 6 关的入口和原构建场景列表；写入失败回滚本次改动。

## Acceptance criteria

- [x] 原背景尺寸 1440 × 1560，场景直接绑定 53 张新绘和 51 张共享物件。
- [x] APK 第 22 关的 170 个位置、比例、旋转、绘制顺序、24 类和 34 个订单一致。
- [x] 第 6 关入口、横移、HUD、点击拾取及重玩在 Unity 验证。
- [x] Foundation 规范、Unity EditMode 与第 7 关 PlayMode 验证通过。

## Verification matrix

| Boundary | Evidence |
| --- | --- |
| 资源与数据 | 验证 PNG 哈希、精灵尺寸、居中锚点、引用归属和关卡认证。 |
| 通关 | 使用正式拾取命令完成一条整关路线，验证胜利和重玩。 |
| 交互 | Unity PlayMode 从第 6 关进入，检查竖屏横移、HUD、拾取和重玩。 |
| 项目 | 封装变更前运行 Foundation 校验和 Unity 回归测试。 |

## Definition of Done

- [x] 检查第 7 关与第 6 关顺序及 Unity 场景引用。
- [x] 通关、重玩及回归验证有可复核的结果，记录设备验证边界。

## 验证结果

- Unity 读回 104 个物件 Sprite（53 张新绘、51 张直接引用）、170 次摆放、34 个订单及 24 类；背景为原定 1440 × 1560 美式新英格兰乡村风。全部锚点保持居中。
- 在默认两箱五格下，实际拾取命令完成 170 次拾取并胜利，暂存峰值 3 格，重开恢复 170 件。
- PlayMode 1 项通过。模拟第 6 关胜利后从实际按钮进入第 7 关，检查 360:780 竖屏横移、HUD 固定、拾取动画和重玩。
- EditMode 23 项通过。项目规范 0 警告。验证环境为 Unity Editor，真机触屏未复测。
