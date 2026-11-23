---
id: shared-item-redraw
title: 共用物件品类校正
status: Verified
owner: Project
created: 2026-11-17
updated: 2026-11-17
---

# 共用物件品类校正

## Goal

将已确认的 22 张重绘 Sprite 替换到 Clutter Hunt。按成品透明边缘更新所有引用关卡的点击轮廓，使图形、订单品类和点击区域一致。

## User-visible behavior

- Level02 至 Level06 在原摆位显示新版精灵，可点击范围跟随其可见造型。保留画布、居中锚点、缩放、镜像、角度、绘制顺序及订单数量和顺序。
- 受影响的订单名称采用原品类：废纸、果皮、啤酒瓶、短裙、梳子、纸杯。物品 ID 和类别编号保持原值。

## Out of scope

新增关卡或物件、变更场景或 Prefab、调整规则与覆盖阈值、改动存档或 Foundation 包。

## Ownership and architecture

- 游戏资源由项目拥有。Level02 至 Level06 的 FirstLevelView 继续直接引用 Assets/Sprites 中的同一 Sprite 和 Assets/Levels 下的认证密文。按精灵 GUID 找到受影响的场景，同 ID 共享精灵只替换源文件。
- 点击多边形沿用 LevelShape.rings、BoardGeometry 和现有 QFramework StartLevelCommand / PickLevelItemCommand。密文保留现有格式，在内存中验证并重新认证。无运行时代码改动。

## State and persistence

关卡版本、玩家存档和状态变更路径保持原有定义。

## UI, prefab, scene, and Inspector impact

替换现有 PNG 及对应关卡数据，保留原 Sprite 导入设置、GUID、Inspector 引用及 FirstLevelView 生命周期。订单标签在原位置更新，不改变 UI 管理方式。

## Integrations and failure behavior

应用前核对当前文件指纹及回滚备份，任何写入失败恢复本次已替换的文件。原认证密文的读取失败沿用现有提示。

## Acceptance criteria

- [x] 22 个已批准 PNG 的资源 ID、尺寸和透明边距通过验证。
- [x] 只更新实际引用这些精灵的 Level02 至 Level06 关卡数据，保留摆放、规则、订单编号和数量。
- [x] Unity 读回 Sprite、锚点、轮廓、订单，并完成受影响关卡拾取验证。

## Verification matrix

| Boundary | Evidence |
| --- | --- |
| 资源 | 逐项核对 PNG 哈希、尺寸和 Sprite GUID。 |
| 关卡 | 验证密文认证、引用和多轮廓，比较变更前后摆放及订单。 |
| 项目 | 运行 Foundation 校验及 Unity EditMode 测试。 |
| 拾取 | 用正式拾取命令验证受影响关卡的完整路线与重玩。 |

## Definition of Done

- [x] 资源及数据应用到当前项目，核对导入和原场景引用。
- [x] Foundation 校验及 Unity 验证通过，记录未验证的设备表现。


## 验证结果

- Unity 已刷新并读回 Level02 至 Level06 的 39 条受影响场景引用。22 张 Sprite 的原导入设置、中心锚点和全部场景文件经校验保持原值。
- 在 Unity 使用项目正式拾取命令走完 Level02、Level03、Level04、Level05 和 Level06，分别拾取 80、200、203、200 和 191 件。默认暂存下峰值分别为 3、4、4、4 和 4 格，全部胜利且重开复位。
- Foundation 校验通过（0 警告）。ClutterHunt.Level.Tests 的 23 项 EditMode 测试全部通过。验证环境为 Unity Editor，真机触屏未复测。
