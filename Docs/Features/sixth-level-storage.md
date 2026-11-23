---
id: sixth-level-storage
title: 第六关额外收纳位
status: Verified
owner: Project
created: 2026-11-17
updated: 2026-11-17
---

# 第六关额外收纳位

## Goal

第三个收纳箱与两个额外暂存格支持直接点击解锁。

## User-visible behavior

第三个箱子显示「点击解锁」，两个额外暂存格显示「解锁」。三处可独立点击。第三箱领取下一笔待分配订单，并接收已有的匹配暂存物品；每解锁一格就增加一格容量。解锁保留至本局结束，重玩复位。

## Out of scope

跨局保存和其他关卡的广告入口。

## Ownership and architecture

关卡开关在 `Assets/Levels/Level06.bytes` 的认证加密数据中。HUD 复用场景直接引用的箱子和暂存格 Sprite，沿用拾取动画、画布输入门控和弹窗生命周期。Controller 发送命令，System 管理订单分配、暂存匹配及结算，Model 保存本局状态。

## Acceptance criteria

- 第六关可离线通过三个按钮解锁，暂存格可以反向打开。
- 物品可进入额外箱格，第三箱参与胜负结算，重玩复位。
- 关闭开关的关卡沿用原来的容量和广告入口。

## Verification matrix

| 检查 | 方式 |
| --- | --- |
| HUD 与重玩 | Unity PlayMode 点击真实控件 |
| 订单与容量 | Unity EditMode 命令测试 |
| 项目规范 | Foundation 项目校验 |

## Definition of Done

测试通过，应用到实际 Unity 项目。

## 验证结果

- Unity EditMode 23 项通过，覆盖第三箱接单与胜利条件、暂存容量、反向解锁和重玩复位。
- Unity PlayMode 2 项通过，覆盖第六关的三个实际按钮和重玩，以及第五关原有广告入口。
- 核验认证加密数据只增加解锁开关，原有 191 个物品摆位和 36 个订单一致。
