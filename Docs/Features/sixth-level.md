---
id: sixth-level
title: 社区健身工作室
status: Verified
owner: Project
created: 2026-11-17
updated: 2026-11-17
---

# 社区健身工作室

## Goal

以 APK 第 24 关搭建项目第 6 关。使用已确认的 V2 旧厂房改造美式健身工作室背景，保留原版 191 个物品的摆位、绘制顺序及 36 个订单。131 个物品 Sprite 中，65 个直接引用第 2、3、4、5 关的重绘成品，66 个按健身房修改清单重绘。

## User-visible behavior

第 5 关胜利页进入第 6 关。横移、固定 HUD、五格暂存、拾取反馈、落箱动画及重玩沿用现有流程。

## Out of scope

运行时玩法改动与进度存档。

## Ownership and architecture

`Assets/Scenes/Level06.unity` 直接绑定 `Assets/Levels/Level06.bytes`、`Assets/Sprites/Level06/FitnessStudio.png` 和物品 Sprite。新 Sprite 放在 `Assets/Sprites/Level06/Items`，共享 Sprite 由场景直接引用。沿用认证加密和现有 QFramework Command、Model、System 和场景 ViewController。点击多边形来自最终 Sprite 的透明边缘，保留可点部位、空洞及独立部件。

场景根沿用现有安全区、Pages、Effects、Toasts 和 Replace 弹窗。视图拥有动画和输入门控，重玩复位，切场景释放。资源随场景引用加载，无新增持久化状态、SDK、联网依赖或运行时代码。

## Acceptance criteria

- [x] 核对 131 张 PNG、191 个摆放、36 个订单及 65 个共享引用。验证背景和场景配置。
- [x] 逐项验证最终透明轮廓和原坐标映射，检查完整叠放效果。
- [x] 通过 Foundation 项目检查、Unity 编译及已有 EditMode 测试。
- [x] 用实际拾取命令验证一条完整路线、暂存容量、胜利和重开。核对第五关入口和构建场景。

## Verification matrix

| 检查 | 证据 |
| --- | --- |
| 素材与摆放 | 对照原图、透明轮廓、摆位和叠图 |
| Unity | 构建场景引用、编译及回归、完整路线、重玩 |

## Definition of Done

完成全部重绘、验证通过并导入实际项目后关闭。

## 验证结果

- 65 张 PNG 直接复用，其中第 2 关 3 张、第 3 关 10 张、第 4 关 43 张、第 5 关 9 张。其余 66 张按清单重绘。
- 使用 1440 × 1560 的 V2 美式健身工作室背景。按最终透明轮廓生成点击范围，复核原版坐标、缩放、旋转和绘制顺序。
- Unity 验证副本完成 191 次拾取和 36 个订单，暂存峰值 4 格，重玩复位。19 项 EditMode 测试全部通过。
- PlayMode 验证从第 5 关胜利页进入第 6 关，以及竖屏下的棋盘与背景横移、HUD 固定、拾取动画和重玩。真机触摸待验证。
