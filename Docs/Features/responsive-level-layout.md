---
id: responsive-level-layout
title: 关卡手机屏幕适配
status: Verified
owner: Project
created: 2026-11-16
updated: 2026-11-16
---

# 关卡手机屏幕适配

## Goal

第一至第四关在不同纵横比和屏幕安全区的竖屏手机上完整显示并可以操作。

## User-visible behavior

- 标题、设置、订单箱和暂存栏按实际安全区缩放，标题贴齐安全区顶部。
- 背景铺满画布，棋盘与背景使用同一场景变换。横移以画面边缘为限，滑动、点击和拾取落点与画面一致。
- 重玩弹窗覆盖全屏并阻止棋盘交互。屏幕尺寸或安全区改变时重新布局。

## Out of scope

关卡数据、物品摆放、美术资源、订单和拾取玩法、场景 Inspector 绑定。

## Ownership and architecture

`PortraitScale` 管理画布、安全区、背景和棋盘的投影。`FirstLevelView` 管理 Pages、Popups、Effects 及输入门控。命令和模型继续处理拾取、重玩以及状态。没有存档或 SDK 变更。

## UI, prefab, scene, and Inspector impact

四关共享同一个运行时布局。场景现有 Sprite 直接引用继续由关卡视图持有。Pages 内场景与 HUD 使用不同坐标，唯一 Canvas 继续控制排序。弹窗继续复用 Replace 模式并在关闭时恢复页面输入，所有临时对象随场景销毁。

## Performance considerations

安全区和画布尺寸按帧比较，尺寸变化时才更新根变换。拖动只更新棋盘位置和背景取样。

## Acceptance criteria

屏幕变更时重新计算布局，安全区内可看见并操作控件，棋盘与背景保持对齐。

## Verification matrix

| 边界 | 验证 |
| --- | --- |
| 安全区 | 有刘海和无刘海设备中的 HUD 完整可见 |
| 背景和交互 | 完整屏幕尺寸内取样，左右边界物品与背景同步，飞行对准订单 |
| 层级 | 重玩弹窗的遮罩覆盖画布，关闭后棋盘可继续操作 |
| 回归和规范 | Unity 无新增编译错误，EditMode 测试与项目检查通过 |

## Definition of Done

- Unity Device Simulator 第四关通过 iPhone 12 Pro Max 1284 × 2778、iPhone SE 第二代 750 × 1334、Pixel 5 1080 × 2340 检查。每种设备两端取样范围在背景内，右侧输入可命中。
- Pixel 5 上第一至第三关的 HUD、背景与物品映射通过检查。第四关在 iPhone 12 Pro Max 上验证弹窗覆盖与阻断、关闭后恢复输入、左右拖动、点中物品和飞行起点。
- Unity EditMode 19 项通过。Game Foundation 项目检查通过。Unity Console 无错误。
- 验证环境为模拟器，尚未进行实体设备测试。
