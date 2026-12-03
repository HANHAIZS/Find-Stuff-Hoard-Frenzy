---
id: tidy-room-level-12
title: 重制书房接入第12关
status: Implementing
owner: Project
created: 2026-12-01
updated: 2026-12-01
---

## Goal
把已经完成导入和UI回归的重制书房加入正式目录，作为第12关，供顺序游玩及现有DEV面板直接选择。

## Ownership and architecture
复用唯一ClutterHuntApp、共享Gameplay、现有LevelPresentationProvider和DEV面板。总关卡数12；前11关目录键和关卡内容不变，仅第11关nextLevel由0改12；第12关nextLevel=0。新Presentation为Assets/Resources/Levels/Presentations/Level12.asset，Resources键Levels/Presentations/Level12；直接引用已导入书房背景、25种物品、CHL和已修复的底部续图材质，不复制美术。更新现有Editor路径映射和旧导入器的尾关指向，以免重新验证/生成目录时丢失第12关。

## State, UI and persistence
不变更存档版本；现有CompletedThrough规则按Count12处理。DEV目录按ConfiguredLevels自动出现12，不新增UI组件，不改按钮和层级。无需新场景或Build Settings。按原依赖加载/释放规则管理资源，无新SDK或网络依赖。试玩验证使用MemorySaveStore，不写玩家进度。

## Acceptance criteria
- [ ] 第12关目录与资源可由实际Resources加载，前11个目录键保持原值。
- [ ] 全12关Presentation.Validate及Editor.ValidateExport通过；11→12→0导航正确。
- [ ] 实际Gameplay以第12关加载书房与续图，26次UI拾取完成Won。
- [ ] DEV目录包含12，进度从11可进入12；不修改真实存档。
- [ ] 项目规范、编译、EditMode测试与控制台问题如实记录。
- [ ] 恢复原场景、GameView与PlayMode设置，保留正式第12关配置。

## Performance
复用现有纹理和材质引用，无额外重复美术、每帧逻辑或新的启动常驻对象。

## User-visible behavior
顺序通关第11关进入书房第12关。DEV选关列表显示12。原有书房背景底部续图和26件拾取行为保持。

## Out of scope
不批量重制其他关卡，不替换前11关美术，不修改真实存档，不发布设备版本。

## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Catalog and navigation | catalog-readback.json, 12 presentations | Pending |
| Runtime | Level12 Gameplay UI replay and screenshot | Pending |
| Compilation / conventions | Console and Python validator | Pending |
| EditMode | Unity test job | Pending |

## Definition of Done
- [ ] 全12关及11→12→0导航验证通过。
- [ ] 第12关完整拾取和底部背景通过。
- [ ] 测试结果、未执行设备核验和环境恢复如实记录。
