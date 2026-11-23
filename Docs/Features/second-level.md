---
id: second-level
title: 谁的房间
status: Verified
owner: Project
created: 2026-11-13
updated: 2026-11-16
---

# 谁的房间

## Goal

项目第二关使用明亮法式公寓卧室，以及 APK 第 2 关的 80 个摆放、16 个订单和 15 个类别。玩家可从第一关进入，通关后可进入第三关。

## User-visible behavior

- 进入关卡时开放帽子 6 和交通玩具 5 两个订单，使用现有五格暂存。订单按 APK 的顺序补位。
- 可左右拖动查看整张背景。背景和物品同步横移，HUD 固定。拾取、落箱和重玩沿用现有流程。
- 法式卧室使用 1220 × 1560 构图。窗台、床头柜、床面和地板与 APK 第 2 关的摆放对应。

## Out of scope

联网广告和新的存档结构。

## Ownership and architecture

Level02 直接引用 `Assets/Levels/Level02.bytes` 和 `Assets/Sprites/Level02/BedroomWide.png`。场景绑定 65 个物品 Sprite，其中 11 张来自第三关、28 张来自第四关，26 张新图位于 `Assets/Sprites/Level02/Redrawn`。先按物品 ID 和原始图核对共享成品，每个共享 Sprite 直接绑定已有资产。Unity 在场景加载时读取场景引用，实例随场景销毁。

现有 FirstLevelView 挂载 Pages、Popups、Effects 和 Toasts，复用现有 Replace、输入门控与横移控制。命令、LevelModel 和 LevelSystem 管理拾取、订单与暂存。配置沿用认证加密格式，点击轮廓从最终 PNG 的透明边缘重建。没有新增 Prefab 或外部依赖。

## Acceptance criteria

- 80 条摆放的物品、坐标、旋转、缩放、镜像、叠放顺序，以及 16 条订单的类别、数量和顺序均与 APK 第 2 关一致。
- 39 张已有成品直接引用，26 张新 Sprite 按清单重绘。全部物品拥有与透明像素相符的点击轮廓。
- 在五格暂存、两箱的现有玩法中可通关并重玩。构建设置保留 Level01、Level02 和 Level03。

## Verification matrix

| 检查 | 方法 |
| --- | --- |
| 密文与引用 | 确认 Unity 读取新版背景、16 单、80 个摆放及 65 张 Sprite 的导入尺寸与绑定。 |
| 摆放 | 用最终 PNG 在法式卧室上叠图，检查窗台、柜面和床沿。 |
| 拾取 | 通过正式 Unity 拾取命令收完 80 件，记录暂存峰值并验证重玩。 |
| 项目规范 | 运行 Unity EditMode 和 Foundation 项目检查。 |

## Definition of Done

背景、新物品、复用引用和加密配置通过验收，Unity 通关与回归测试有记录。

## 验收记录

- 使用 65 张最终 PNG 检查 APK 的 80 个摆放。点击轮廓与前景遮罩的最低交并比高于 99%。
- Unity 批处理读回 1220 × 1560 法式卧室、39 张共享 Sprite 和 26 张新增 Sprite，通过正式拾取命令完成 80 件。暂存峰值 3 格，重玩恢复全部物品。
- 19 项 EditMode 测试通过。图形编辑器触屏操作待复测。
