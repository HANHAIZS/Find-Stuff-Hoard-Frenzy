---
id: order-box-landing
title: 收纳箱落物跃动
status: Verified
owner: Project
created: 2026-11-16
updated: 2026-11-16
---

# 收纳箱落物跃动

## Goal

物品飞入订单箱的一刻给对应箱子一次短促的受力反馈。

## User-visible behavior

第一到第四关使用同一套订单 HUD。物品落箱时，箱体连同文字和计数轻压、上弹一次并复位。暂存格接收物品时箱体不动。收满订单的绿勾跟随箱体。重玩复位。

## Out of scope

暂存格动效、音效、修改订单配置和拾取规则。

## Ownership and architecture

FirstLevelView 在既有飞行动画结束时触发对应 RectTransform 的局部变换。订单数据和输入仍由原有流程处理。每只箱子最多一个跃动协程，重启覆盖旧动画，重玩停止并复位。场景销毁释放视图和动画。

## Acceptance criteria

落箱时才触发；只移动收货的箱子；复位后回到原位置和比例；普通入箱、收满和暂存都覆盖。

## Verification matrix

| 检查 | 验证 |
| --- | --- |
| 动画曲线 | EditMode 验证轻压、上弹和复位。 |
| 交互 | 第四关 Play Mode 验证左右箱共 61 次落箱，其中 11 次收满时绿勾跟随。暂存不跳，跃动中重玩回到原位。 |
| 项目规范 | Foundation 校验通过，14 项 EditMode 测试通过。 |

## Definition of Done

共享订单界面能在实际落箱时显示动作，重玩复位，切关时场景释放动作。
